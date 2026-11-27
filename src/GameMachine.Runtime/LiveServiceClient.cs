using System.Net.Http.Json;
using GameMachine.Engine;
using Microsoft.AspNetCore.SignalR.Client;

namespace GameMachine.Runtime;

public sealed record MatchmakingTicket(string RoomCode, string GameId, string Region, string Status, int PlayersInRoom);

/// <summary>
/// Full Real-Time Online Services Client integrating HTTP REST + Microsoft.AspNetCore.SignalR.Client
/// for live leaderboard updates, Orleans matchmaking lobbies, co-op score broadcasts, and Spectator Mode.
/// Always degrades gracefully to Offline-First mode with zero frame hitches.
/// </summary>
public sealed class LiveServiceClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly GameSettings _settings;
    private HubConnection? _hub;

    public bool IsOnline { get; private set; }
    public bool IsSignalRConnected => _hub?.State == HubConnectionState.Connected;
    public string StatusSummary { get; private set; } = "OFFLINE READY";
    public string LastRealtimeFeed { get; private set; } = string.Empty;
    public MatchmakingTicket? ActiveTicket { get; private set; }

    public LiveServiceClient(GameSettings settings)
    {
        _settings = settings;
        _http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(950) };
    }

    public async Task ProbeHealthAsync()
    {
        if (!_settings.EnableOnlineSync || string.IsNullOrWhiteSpace(_settings.LiveServiceUrl))
        {
            IsOnline = false;
            StatusSummary = "OFFLINE MODE";
            return;
        }

        try
        {
            string baseUrl = _settings.LiveServiceUrl.TrimEnd('/');
            using var resp = await _http.GetAsync(baseUrl + "/api/health");
            IsOnline = resp.IsSuccessStatusCode;
            StatusSummary = IsOnline ? "ONLINE · SIGNALR" : "OFFLINE READY";
            if (IsOnline)
                await ConnectSignalRAsync(baseUrl + "/hubs/arcade");
        }
        catch
        {
            IsOnline = false;
            StatusSummary = "OFFLINE READY";
        }
    }

    private async Task ConnectSignalRAsync(string hubUrl)
    {
        try
        {
            if (_hub is not null && _hub.State == HubConnectionState.Connected) return;
            _hub = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();

            _hub.On<object>("LeaderboardUpdated", _ => LastRealtimeFeed = "LIVE: New Global High Score Posted!");
            _hub.On<object>("PlayerJoined", _ => LastRealtimeFeed = "LOBBY: Co-op Challenger Joined!");
            _hub.On<object>("SpectatorJoined", _ => LastRealtimeFeed = "SPECTATOR: Viewer Joined Arena!");
            await _hub.StartAsync();
        }
        catch
        {
            // Keep HTTP online even if websocket upgrade is blocked by local firewall
        }
    }

    public void SubmitScoreFireAndForget(string gameId, string playerName, int score)
    {
        if (!IsOnline || !_settings.EnableOnlineSync || score <= 0) return;
        _ = Task.Run(async () =>
        {
            try
            {
                string url = _settings.LiveServiceUrl.TrimEnd('/') + "/api/leaderboards";
                await _http.PostAsJsonAsync(url, new
                {
                    gameId,
                    playerName,
                    score,
                    region = "ID",
                    recordedUtc = DateTime.UtcNow
                });
                if (_hub?.State == HubConnectionState.Connected && ActiveTicket is not null)
                    await _hub.InvokeAsync("BroadcastScore", ActiveTicket.RoomCode, playerName, score);
            }
            catch { }
        });
    }

    public async Task<MatchmakingTicket> RequestMatchmakingAsync(string gameId, string playerName)
    {
        if (IsOnline && _settings.EnableOnlineSync)
        {
            try
            {
                string url = _settings.LiveServiceUrl.TrimEnd('/') + "/api/matchmaking/join";
                using var resp = await _http.PostAsJsonAsync(url, new { gameId, playerName, region = "ID" });
                if (resp.IsSuccessStatusCode)
                {
                    var ticket = await resp.Content.ReadFromJsonAsync<MatchmakingTicket>();
                    if (ticket is not null)
                    {
                        ActiveTicket = ticket;
                        if (_hub?.State == HubConnectionState.Connected)
                            await _hub.InvokeAsync("JoinLobby", ticket.RoomCode, playerName);
                        return ticket;
                    }
                }
            }
            catch { }
        }

        ActiveTicket = new MatchmakingTicket($"SYB-{Random.Shared.Next(1000, 9999)}", gameId, "LOCAL", "READY", 2);
        return ActiveTicket;
    }

    public void Dispose()
    {
        _http.Dispose();
        if (_hub is not null) _ = _hub.DisposeAsync();
    }
}
