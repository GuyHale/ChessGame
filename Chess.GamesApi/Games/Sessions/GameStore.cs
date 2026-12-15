using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Chess.GamesApi.Entities;

namespace Chess.GamesApi.Games.Sessions;

// Holds every game in memory. Games are lost when the API restarts.
public class GameStore
{
    private readonly ConcurrentDictionary<Guid, GameSession> _sessions = new();
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly ILogger<GameSession> _logger;

    public GameStore(IHostApplicationLifetime applicationLifetime, ILogger<GameSession> logger)
    {
        _applicationLifetime = applicationLifetime;
        _logger = logger;
    }

    public GameSession Create(GameMode mode)
    {
        var session = new GameSession(Guid.NewGuid(), mode, _applicationLifetime.ApplicationStopping, _logger);
        _sessions[session.Id] = session;

        _ = Task.Run(session.RunAsync);

        return session;
    }

    public bool TryGet(Guid id, [MaybeNullWhen(false)] out GameSession session)
        => _sessions.TryGetValue(id, out session);

    // Removes games that finished a while ago, and unfinished games nobody has touched for longer.
    public int RemoveExpired(DateTimeOffset now, TimeSpan completedRetention, TimeSpan idleTimeout)
    {
        var removed = 0;

        foreach (var session in _sessions.Values)
        {
            var isExpired = session.CompletedAt is { } completedAt
                ? now - completedAt > completedRetention
                : now - session.LastActivity > idleTimeout;

            if (isExpired && _sessions.TryRemove(session.Id, out _))
            {
                session.Stop();
                removed++;
            }
        }

        return removed;
    }
}
