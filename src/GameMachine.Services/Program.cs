using System.Diagnostics.Metrics;
using System.Text.Json;
using GameMachine.Services.Data;
using GameMachine.Services.Grains;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Orleans;
using Orleans.Hosting;

var builder = WebApplication.CreateBuilder(args);

// 1. Entity Framework Core (PostgreSQL when configured in Docker/Cloud, zero-config SQLite locally!)
string? pgConn = builder.Configuration.GetConnectionString("Postgres");
string sqlitePath = builder.Configuration["Storage:SqlitePath"] ?? Path.Combine(AppContext.BaseDirectory, "gamemachine_services.db");
builder.Services.AddDbContext<ArcadeDbContext>(opts =>
{
    if (!string.IsNullOrWhiteSpace(pgConn))
        opts.UseNpgsql(pgConn);
    else
        opts.UseSqlite($"Data Source={sqlitePath}");
});

// 2. Distributed Caching (Redis in Docker/Azure, automatic MemoryCache fallback locally)
string? redisConn = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConn))
    builder.Services.AddStackExchangeRedisCache(o => { o.Configuration = redisConn; o.InstanceName = "GameMachine:"; });
else
    builder.Services.AddDistributedMemoryCache();

// 3. Microsoft Orleans Silo for stateful Matchmaking & Co-op Lobby Grains
int siloPort = int.TryParse(builder.Configuration["Orleans:SiloPort"], out int sp) ? sp : (builder.Environment.IsEnvironment("Testing") ? Random.Shared.Next(21000, 25000) : 11111);
int gwPort   = int.TryParse(builder.Configuration["Orleans:GatewayPort"], out int gp) ? gp : (builder.Environment.IsEnvironment("Testing") ? Random.Shared.Next(25001, 29000) : 30000);
builder.Host.UseOrleans(silo => silo.UseLocalhostClustering(siloPort: siloPort, gatewayPort: gwPort));

// 4. OpenTelemetry Tracing & Custom Arcade Metrics
var arcadeMeter = new Meter("GameMachine.Services", "4.0.0");
var scoreCounter = arcadeMeter.CreateCounter<long>("gamemachine.scores.submitted");
var matchCounter = arcadeMeter.CreateCounter<long>("gamemachine.matchmaking.joins");
builder.Services.AddOpenTelemetry()
    .WithTracing(t => t.AddAspNetCoreInstrumentation())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddMeter("GameMachine.Services"));

// 5. SignalR Realtime Multiplayer & Spectator Hub
builder.Services.AddSignalR();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();

// Ensure EF Core database & seed data initialized
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ArcadeDbContext>();
    ArcadeDbContext.EnsureSeeded(db);
}

long totalRequests = 0;
app.Use(async (ctx, next) =>
{
    Interlocked.Increment(ref totalRequests);
    await next();
});

var tournaments = new[]
{
    new TournamentEvent("weekly-velocity", "Neon Velocity Weekly Cup", "Weekly", "sunset-horizon-3d", "Active", 2500),
    new TournamentEvent("monthly-iron-ring", "Syubadubin Grand 3D Championship", "Monthly", "poly-fighters-3d", "Active", 5000),
    new TournamentEvent("seasonal-rally", "Season 01: Canyon Rally Invitational", "Seasonal", "canyon-rally-3d", "Active", 3500),
    new TournamentEvent("community-sky-ace", "Community Starfighter Ace Marathon", "Community", "afterburn-strike-3d", "Active", 2000)
};

app.MapGet("/api/health", (IConfiguration cfg) => Results.Ok(new
{
    service = "Game Machine Live Services v5.0 (EF Core + Redis + Orleans + SignalR + OpenTelemetry)",
    studio = "Syubadubin Studios",
    creator = "Ariana Mischa Fadhila",
    database = string.IsNullOrWhiteSpace(cfg.GetConnectionString("Postgres")) ? "SQLite" : "PostgreSQL",
    cache = string.IsNullOrWhiteSpace(cfg.GetConnectionString("Redis")) ? "MemoryDistributed" : "Redis",
    catalogGames = 100,
    status = "healthy",
    utc = DateTime.UtcNow
}));

app.MapGet("/api/metrics", async (ArcadeDbContext db) => Results.Ok(new
{
    requestsTotal = Interlocked.Read(ref totalRequests),
    leaderboardEntries = await db.Leaderboards.CountAsync(),
    memoryMb = GC.GetTotalMemory(false) / (1024 * 1024),
    uptimeUtc = DateTime.UtcNow
}));

app.MapGet("/api/leaderboards", async (string? gameId, string? region, string? season, ArcadeDbContext db, IDistributedCache cache) =>
{
    string cacheKey = $"lb:{gameId ?? "*"}:{region ?? "*"}:{season ?? "*"}";
    string? cached = await cache.GetStringAsync(cacheKey);
    if (!string.IsNullOrEmpty(cached))
        return Results.Content(cached, "application/json");

    var q = db.Leaderboards.AsNoTracking().AsQueryable();
    if (!string.IsNullOrWhiteSpace(gameId)) q = q.Where(x => x.GameId == gameId);
    if (!string.IsNullOrWhiteSpace(region)) q = q.Where(x => x.Region == region.ToUpperInvariant());
    if (!string.IsNullOrWhiteSpace(season)) q = q.Where(x => x.Season == season.ToUpperInvariant());

    var list = await q.OrderByDescending(x => x.Score).Take(50).ToListAsync();
    string json = JsonSerializer.Serialize(list);
    await cache.SetStringAsync(cacheKey, json, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15) });
    return Results.Content(json, "application/json");
});

app.MapPost("/api/leaderboards", async (ScoreSubmission submission, ArcadeDbContext db, IDistributedCache cache, IHubContext<ArcadeHub> hub) =>
{
    var entity = new LeaderboardEntity
    {
        GameId = string.IsNullOrWhiteSpace(submission.GameId) ? "neon-muncher" : submission.GameId.Trim().ToLowerInvariant(),
        PlayerName = string.IsNullOrWhiteSpace(submission.PlayerName) ? "PLAYER" : submission.PlayerName.Trim().ToUpperInvariant(),
        Score = Math.Max(0, submission.Score),
        Region = string.IsNullOrWhiteSpace(submission.Region) ? "ID" : submission.Region.Trim().ToUpperInvariant(),
        Season = "S01",
        RecordedUtc = DateTime.UtcNow
    };
    db.Leaderboards.Add(entity);
    await db.SaveChangesAsync();
    scoreCounter.Add(1);

    await cache.RemoveAsync("lb:*:*:*");
    await cache.RemoveAsync($"lb:{entity.GameId}:*:*");
    await hub.Clients.All.SendAsync("LeaderboardUpdated", entity);
    return Results.Created($"/api/leaderboards?gameId={entity.GameId}", entity);
});

app.MapPost("/api/matchmaking/join", async (MatchmakingRequest req, IGrainFactory grains) =>
{
    string region = string.IsNullOrWhiteSpace(req.Region) ? "ID" : req.Region.Trim().ToUpperInvariant();
    string key = $"{req.GameId.Trim().ToLowerInvariant()}:{region}";
    var grain = grains.GetGrain<IMatchmakingGrain>(key);
    var state = await grain.JoinAsync(req.GameId, req.PlayerName, region);
    matchCounter.Add(1);
    return Results.Ok(state);
});

app.MapGet("/api/tournaments", () => Results.Ok(tournaments));
app.MapHub<ArcadeHub>("/hubs/arcade");

app.Run();

public sealed record ScoreSubmission(string GameId, string PlayerName, int Score, string Region, DateTime RecordedUtc);
public sealed record TournamentEvent(string Id, string Title, string Cadence, string FeaturedGameId, string Status, int PrizeTokens);
public sealed record MatchmakingRequest(string GameId, string PlayerName, string Region);

public sealed class ArcadeHub : Hub
{
    public async Task JoinLobby(string roomCode, string playerName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);
        await Clients.Group(roomCode).SendAsync("PlayerJoined", new { roomCode, playerName, utc = DateTime.UtcNow });
    }

    public async Task SpectateLobby(string roomCode, string spectatorName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);
        await Clients.Group(roomCode).SendAsync("SpectatorJoined", new { roomCode, spectatorName, utc = DateTime.UtcNow });
    }

    public async Task BroadcastScore(string roomCode, string playerName, int score)
    {
        await Clients.Group(roomCode).SendAsync("LiveScore", new { playerName, score });
    }

    /// <summary>
    /// Ultra-low-latency GGPO Rollback input frame relay to peer(s) in the same Co-op / PvP room.
    /// </summary>
    public async Task SendInputFrame(string roomCode, uint frame, sbyte moveX, sbyte moveY, ushort buttonMask, uint checksum)
    {
        await Clients.OthersInGroup(roomCode).SendAsync("RemoteInputFrame", frame, moveX, moveY, buttonMask, checksum);
    }

    /// <summary>
    /// Round-trip ping echo for live Netplay latency (ms) display and adaptive input delay.
    /// </summary>
    public async Task RequestSyncPing(string roomCode, long clientTimestampMs)
    {
        await Clients.Caller.SendAsync("SyncPong", roomCode, clientTimestampMs);
    }
}

public partial class Program { }
