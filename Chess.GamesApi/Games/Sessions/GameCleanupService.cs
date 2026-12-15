namespace Chess.GamesApi.Games.Sessions;

public class GameCleanupService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan CompletedRetention = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    private readonly GameStore _gameStore;
    private readonly ILogger<GameCleanupService> _logger;

    public GameCleanupService(GameStore gameStore, ILogger<GameCleanupService> logger)
    {
        _gameStore = gameStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var removed = _gameStore.RemoveExpired(DateTimeOffset.UtcNow, CompletedRetention, IdleTimeout);
            if (removed > 0)
            {
                _logger.LogInformation("Removed {Count} expired games", removed);
            }
        }
    }
}
