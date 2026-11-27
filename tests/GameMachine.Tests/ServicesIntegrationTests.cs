using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
        }
        finally
        {
            try { if (File.Exists(tempDb)) File.Delete(tempDb); } catch { }
        }
    }
}
