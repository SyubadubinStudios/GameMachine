using System.Net.Http.Json;
using GameMachine.Engine;
using Microsoft.AspNetCore.SignalR.Client;

namespace GameMachine.Runtime;

public sealed record MatchmakingTicket(string RoomCode, string GameId, string Region, string Status, int PlayersInRoom);

/// <summary>
/// Full Real-Time Online Services &amp; Rollback Netplay Client integrating HTTP REST + Microsoft.AspNetCore.SignalR.Client
/// for live leaderboard updates, Orleans matchmaking lobbies, GGPO-style input frame sync, and Spectator Mode.
/// Always degrades gracefully to Offline-First mode with zero frame hitches.
/// </summary>
public sealed class LiveServiceClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly GameSettings _settings;
    private HubConnection? _hub;

    public RollbackNetcodeSession Netplay { get; } = new();
    public bool IsOnline { get; private set; }
    public bool IsSignalRConnected => _hub?.State == HubConnectionState.Connected;
    public string StatusSummary { get; private set; } = "OFFLINE READY";
    public string LastRealtimeFeed { get; private set; } = string.Empty;
    public MatchmakingTicket? ActiveTicket { get; private set; }
    private int _pingTickCounter;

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
            _hub.On<object>("PlayerJoined", _ => LastRealtimeFeed = "LOBBY: Online Challenger Joined!");
            _hub.On<object>("SpectatorJoined", _ => LastRealtimeFeed = "SPECTATOR: Viewer Joined Arena!");
            _hub.On<uint, sbyte, sbyte, ushort, uint>("RemoteInputFrame", (frame, mx, my, mask, chk) =>
            {
                Netplay.ReceiveRemotePacket(new NetInputPacket
                {
                    Frame = frame,
                    MoveX = mx,
                    MoveY = my,
                    ButtonMask = mask,
                    Checksum = chk
                });
            });
            _hub.On<string, long>("SyncPong", (_, sentMs) =>
            {
                long rtt = Math.Max(1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - sentMs);
                Netplay.PingMs = (int)Math.Min(999, rtt);
            });

            await _hub.StartAsync();
        }
        catch { }
    }

    public async Task<MatchmakingTicket> StartNetplayAsync(string gameId, string playerName, bool loopbackFallback = false, int inputDelayFrames = 2)
    {
        var ticket = await RequestMatchmakingAsync(gameId, playerName);
        bool useLoopback = loopbackFallback || !IsSignalRConnected;
        Netplay.Start(ticket.RoomCode, inputDelayFrames: inputDelayFrames, loopback: useLoopback);
        LastRealtimeFeed = useLoopback
            ? $"NETPLAY ROLLBACK (SIM) · {ticket.RoomCode}"
            : $"NETPLAY ROLLBACK LIVE · {ticket.RoomCode}";
        return ticket;
    }

    public MatchmakingTicket StartNetplayLocal(string gameId, int inputDelayFrames = 2, string? roomCodeOverride = null)
    {
        string code = string.IsNullOrWhiteSpace(roomCodeOverride)
            ? $"SYB-{Random.Shared.Next(1000, 9999)}"
            : roomCodeOverride;
        ActiveTicket = new MatchmakingTicket(code, gameId, "LOCAL", "READY", 2);
        Netplay.Start(code, inputDelayFrames: inputDelayFrames, loopback: true);
        LastRealtimeFeed = $"NETPLAY ROLLBACK (SIM) · {code}";
        return ActiveTicket;
    }

    public void StopNetplay() => Netplay.Stop();

    public void TickNetplayFrame(PlayerInputState localP1, out PlayerInputState remoteP2, uint stateChecksum = 0)
    {
        var pkt = Netplay.AdvanceFrame(localP1, out remoteP2, stateChecksum);
        if (IsSignalRConnected && !Netplay.IsLoopback && _hub is not null)
        {
            string room = Netplay.RoomCode;
            _ = _hub.SendAsync("SendInputFrame", room, pkt.Frame, pkt.MoveX, pkt.MoveY, pkt.ButtonMask, pkt.Checksum);
            if (++_pingTickCounter >= 120)
            {
                _pingTickCounter = 0;
                _ = _hub.SendAsync("RequestSyncPing", room, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            }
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
        Netplay.Stop();
        _http.Dispose();
        if (_hub is not null) _ = _hub.DisposeAsync();
    }
}
