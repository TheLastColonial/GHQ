using System.Collections.Concurrent;

namespace GHQ.Core.Game;

/// <summary>In-memory store of running games. Replace with persistence later.</summary>
public sealed class GameRegistry
{
    private readonly ConcurrentDictionary<string, GameSession> _games = new();
    private readonly Func<string, GameSession> _factory;

    public GameRegistry(Func<string, GameSession>? factory = null)
    {
        _factory = factory ?? (id => new GameSession(id));
    }

    public GameSession GetOrCreate(string gameId) => _games.GetOrAdd(gameId, _factory);

    public GameSession? Find(string gameId) => _games.TryGetValue(gameId, out var game) ? game : null;
}
