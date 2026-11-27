using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace GameMachine.Tests;

/// <summary>
/// Full end-to-end backend integration tests exercising GameMachine.Services:
/// EF Core 10 (SQLite), Distributed Cache, Microsoft Orleans 10 MatchmakingGrain,
/// OpenTelemetry Metrics, and Minimal APIs.
/// </summary>
public sealed class ServicesIntegrationTests
{
    [Fact]
    public async Task LiveServices_Health_EfCoreLeaderboards_And_OrleansMatchmaking_WorkEndToEnd()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"gm_svc_test_{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(b =>
                {
                    b.UseEnvironment("Testing");
                    b.ConfigureAppConfiguration((_, cfg) =>
                    {
                        cfg.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Storage:SqlitePath"] = tempDb
                        });
                    });
                });

            using var client = factory.CreateClient();

            // 1. Health check
            var healthResp = await client.GetAsync("/api/health");
            Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
            string healthBody = await healthResp.Content.ReadAsStringAsync();
            Assert.Contains("Syubadubin Studios", healthBody);
            Assert.Contains("Ariana Mischa Fadhila", healthBody);

            // 2. Submit score -> EF Core persistence + Cache invalidation
            var postResp = await client.PostAsJsonAsync("/api/leaderboards", new
            {
                gameId = "canyon-rally-3d",
                playerName = "ARIANA_PRO",
                score = 19950,
                region = "ID",
                recordedUtc = DateTime.UtcNow
            });
            Assert.Equal(HttpStatusCode.Created, postResp.StatusCode);

            // 3. Query leaderboard back from EF Core + Distributed Cache
            var lbResp = await client.GetAsync("/api/leaderboards?gameId=canyon-rally-3d");
            Assert.Equal(HttpStatusCode.OK, lbResp.StatusCode);
            string lbJson = await lbResp.Content.ReadAsStringAsync();
            Assert.Contains("ARIANA_PRO", lbJson);
            Assert.Contains("19950", lbJson);

            // 4. Orleans MatchmakingGrain: 2 players join same Game+Region -> room transitions WAITING -> READY!
            var m1 = await client.PostAsJsonAsync("/api/matchmaking/join", new { gameId = "poly-fighters-3d", playerName = "ARIANA", region = "ID" });
            Assert.Equal(HttpStatusCode.OK, m1.StatusCode);
            using var doc1 = JsonDocument.Parse(await m1.Content.ReadAsStringAsync());
            string roomCode = doc1.RootElement.GetProperty("roomCode").GetString()!;
            Assert.StartsWith("SYB-", roomCode);

            var m2 = await client.PostAsJsonAsync("/api/matchmaking/join", new { gameId = "poly-fighters-3d", playerName = "MISCHA", region = "ID" });
            Assert.Equal(HttpStatusCode.OK, m2.StatusCode);
            using var doc2 = JsonDocument.Parse(await m2.Content.ReadAsStringAsync());
            Assert.Equal(roomCode, doc2.RootElement.GetProperty("roomCode").GetString());
            Assert.Equal("READY", doc2.RootElement.GetProperty("status").GetString());
            Assert.Equal(2, doc2.RootElement.GetProperty("playersInRoom").GetInt32());

            // 5. Tournaments & OpenTelemetry Metrics endpoint
            var tResp = await client.GetAsync("/api/tournaments");
            Assert.Equal(HttpStatusCode.OK, tResp.StatusCode);
            var metResp = await client.GetAsync("/api/metrics");
            Assert.Equal(HttpStatusCode.OK, metResp.StatusCode);

            // 6. Real-Time SignalR ArcadeHub GGPO Rollback Frame Relay + SyncPing RTT Verification
            var hubUri = new Uri(factory.Server.BaseAddress, "/hubs/arcade");
            await using var peer1 = new HubConnectionBuilder()
                .WithUrl(hubUri, opts =>
                {
                    opts.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                    opts.Transports = HttpTransportType.LongPolling;
                })
                .Build();
            await using var peer2 = new HubConnectionBuilder()
                .WithUrl(hubUri, opts =>
                {
                    opts.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                    opts.Transports = HttpTransportType.LongPolling;
                })
                .Build();

            var receivedFrameTcs = new TaskCompletionSource<(uint Frame, sbyte Mx, sbyte My, ushort Mask, uint Checksum)>();
            var receivedPongTcs = new TaskCompletionSource<(string Room, long Ts)>();

            peer2.On<uint, sbyte, sbyte, ushort, uint>("RemoteInputFrame", (f, mx, my, mask, chk) =>
                receivedFrameTcs.TrySetResult((f, mx, my, mask, chk)));
            peer1.On<string, long>("SyncPong", (room, ts) =>
                receivedPongTcs.TrySetResult((room, ts)));

            await peer1.StartAsync();
            await peer2.StartAsync();

            await peer1.InvokeAsync("JoinLobby", roomCode, "ARIANA");
            await peer2.InvokeAsync("JoinLobby", roomCode, "MISCHA");

            await peer1.InvokeAsync("SendInputFrame", roomCode, 42u, (sbyte)100, (sbyte)-50, (ushort)0x0015, 0xCAFEu);
            var relayed = await receivedFrameTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(42u, relayed.Frame);
            Assert.Equal((sbyte)100, relayed.Mx);
            Assert.Equal((sbyte)-50, relayed.My);
            Assert.Equal((ushort)0x0015, relayed.Mask);
            Assert.Equal(0xCAFEu, relayed.Checksum);

            long sentMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await peer1.InvokeAsync("RequestSyncPing", roomCode, sentMs);
            var pong = await receivedPongTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(roomCode, pong.Room);
            Assert.Equal(sentMs, pong.Ts);
        }
        finally
        {
            try { if (File.Exists(tempDb)) File.Delete(tempDb); } catch { }
        }
    }
}
