using Orleans;

namespace GameMachine.Services.Grains;

[GenerateSerializer]
public sealed record MatchmakingRoomState(
    [property: Id(0)] string RoomCode,
    [property: Id(1)] string GameId,
    [property: Id(2)] string Region,
    [property: Id(3)] string Status,
    [property: Id(4)] int PlayersInRoom,
    [property: Id(5)] List<string> Players);

public interface IMatchmakingGrain : IGrainWithStringKey
{
    Task<MatchmakingRoomState> JoinAsync(string gameId, string playerName, string region);
    Task<MatchmakingRoomState> GetStateAsync();
}

/// <summary>
/// Microsoft Orleans virtual actor managing stateful low-latency matchmaking &amp; co-op rooms per Game+Region.
/// Scales horizontally across cloud clusters with zero lock contention.
/// </summary>
public sealed class MatchmakingGrain : Grain, IMatchmakingGrain
{
    private readonly List<string> _players = new();
    private string _roomCode = string.Empty;
    private string _gameId = string.Empty;
    private string _region = "ID";

    public Task<MatchmakingRoomState> JoinAsync(string gameId, string playerName, string region)
    {
        if (string.IsNullOrEmpty(_roomCode))
        {
            _roomCode = $"SYB-{Random.Shared.Next(1000, 9999)}";
            _gameId = gameId;
            _region = string.IsNullOrWhiteSpace(region) ? "ID" : region.ToUpperInvariant();
        }

        string clean = string.IsNullOrWhiteSpace(playerName) ? "PLAYER" : playerName.Trim().ToUpperInvariant();
        if (!_players.Contains(clean) && _players.Count < 4)
            _players.Add(clean);

        string status = _players.Count >= 2 ? "READY" : "WAITING";
        return Task.FromResult(new MatchmakingRoomState(_roomCode, _gameId, _region, status, _players.Count, new List<string>(_players)));
    }

    public Task<MatchmakingRoomState> GetStateAsync() =>
        Task.FromResult(new MatchmakingRoomState(_roomCode, _gameId, _region, _players.Count >= 2 ? "READY" : "WAITING", _players.Count, new List<string>(_players)));
}
