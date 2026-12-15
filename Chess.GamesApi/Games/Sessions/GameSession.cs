using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Chess.GamesApi.Contracts;
using Chess.GamesApi.Entities;
using Chess.GamesApi.Games.Players;
using Chess.GamesApi.Games.Standard;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.GamesApi.Games.Sessions;

// A game held between requests: it runs the game loop, keeps every event so late subscribers can catch up,
// and handles the commands a manual game accepts (moves, resignation, draw offers).
public class GameSession
{
    private static readonly TimeSpan RandomPlayerThinkingTime = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan MoveTimeout = TimeSpan.FromSeconds(10);

    private readonly HumanPlayer? _whiteHuman;
    private readonly HumanPlayer? _blackHuman;
    private readonly CancellationTokenSource _lifetime;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _commandLock = new(1, 1);
    private readonly object _eventsLock = new();
    private readonly List<GameEventDto> _events = [];
    private readonly List<Channel<GameEventDto>> _subscribers = [];

    private TaskCompletionSource _nextTurn = NewTurnSignal();
    private ColourType? _drawOfferedBy;
    private bool _isCompleted;

    public GameSession(Guid id,
        GameMode mode,
        CancellationToken appStopping,
        ILogger logger)
    {
        Id = id;
        Mode = mode;
        _logger = logger;
        _lifetime = CancellationTokenSource.CreateLinkedTokenSource(appStopping);
        LastActivity = DateTimeOffset.UtcNow;

        IPlayer white;
        IPlayer black;

        if (mode is GameMode.Manual)
        {
            _whiteHuman = new HumanPlayer("White");
            _blackHuman = new HumanPlayer("Black");
            white = _whiteHuman;
            black = _blackHuman;
        }
        else
        {
            white = new RandomPlayer("Bod", RandomPlayerThinkingTime);
            black = new RandomPlayer("Wood", RandomPlayerThinkingTime);
        }

        Game = new StandardChessGame(white, black);
        Publish(GameEventDto.Started(Game.White, Game.Black, Game.CurrentView.Board));
    }

    public Guid Id { get; }
    public GameMode Mode { get; }
    public StandardChessGame Game { get; }
    public DateTimeOffset LastActivity { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public async Task RunAsync()
    {
        try
        {
            await foreach (var playedTurn in Game.Play(_lifetime.Token))
            {
                LastActivity = DateTimeOffset.UtcNow;

                // An outstanding draw offer lapses once a move is played.
                if (TryClearDrawOffer())
                {
                    Publish(GameEventDto.DrawOffer(null));
                }

                Publish(GameEventDto.FromTurn(playedTurn));
                SignalTurn();
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Game {GameId} stopped unexpectedly", Id);
        }
        finally
        {
            if (Game.Outcome is { } outcome)
            {
                Publish(GameEventDto.Ended(outcome));
                _logger.LogInformation("Game {GameId} ended: {Result} by {Reason}", Id, outcome.Result, outcome.Reason);
            }

            Complete();
            SignalTurn();
        }
    }

    public GameStateDto GetState()
    {
        var view = Game.CurrentView;

        lock (_eventsLock)
        {
            return new GameStateDto(Id,
                Mode,
                Game.White,
                Game.Black,
                view.Ply,
                view.SideToMove,
                view.Board,
                view.LegalMoves,
                view.IsCheck,
                view.Outcome,
                _drawOfferedBy);
        }
    }

    // Replays every event so far, then follows the game live until it ends or the caller stops listening.
    public async IAsyncEnumerable<GameEventDto> SubscribeAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<GameEventDto>(new UnboundedChannelOptions
        {
            SingleReader = true,
        });

        lock (_eventsLock)
        {
            foreach (var gameEvent in _events)
            {
                channel.Writer.TryWrite(gameEvent);
            }

            if (_isCompleted)
            {
                channel.Writer.Complete();
            }
            else
            {
                _subscribers.Add(channel);
            }
        }

        try
        {
            await foreach (var gameEvent in channel.Reader.ReadAllAsync(ct))
            {
                yield return gameEvent;
            }
        }
        finally
        {
            lock (_eventsLock)
            {
                _subscribers.Remove(channel);
            }
        }
    }

    // Plays a move for the side to move and returns once the game has applied it.
    public async Task<GameCommandResult> SubmitMoveAsync(MoveRequest request, CancellationToken ct)
    {
        if (Mode is not GameMode.Manual)
        {
            return GameCommandResult.Conflict("Moves can only be submitted to manual games.");
        }

        await _commandLock.WaitAsync(ct);
        try
        {
            var view = Game.CurrentView;
            if (view.Outcome is not null)
            {
                return GameCommandResult.Conflict("The game is over.");
            }

            var candidates = view.LegalMoves
                .Where(move => move.Start == request.Start && move.End == request.End)
                .ToList();

            if (candidates.Count == 0)
            {
                return GameCommandResult.Invalid("That move is not legal.");
            }

            var matches = candidates.Where(move => move.PromoteTo == request.PromoteTo).ToList();
            if (matches.Count == 0)
            {
                return GameCommandResult.Invalid("Choose a piece to promote to: queen, rook, bishop or knight.");
            }

            Task turnApplied;
            lock (_eventsLock)
            {
                turnApplied = _nextTurn.Task;
            }

            HumanFor(view.SideToMove).TrySubmit(matches[0]);
            LastActivity = DateTimeOffset.UtcNow;

            await turnApplied.WaitAsync(MoveTimeout, ct);
            return GameCommandResult.Ok;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task<GameCommandResult> ResignAsync(ColourType colour, CancellationToken ct)
    {
        if (Mode is not GameMode.Manual)
        {
            return GameCommandResult.Conflict("Only manual games can be resigned.");
        }

        await _commandLock.WaitAsync(ct);
        try
        {
            var winner = colour.IsWhite() ? GameOutcomeType.BlackWin : GameOutcomeType.WhiteWin;
            if (!Game.TryEnd(new GameOutcome(winner, GameEndReason.Resignation)))
            {
                return GameCommandResult.Conflict("The game is over.");
            }

            TryClearDrawOffer();
            LastActivity = DateTimeOffset.UtcNow;
            return GameCommandResult.Ok;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task<GameCommandResult> OfferDrawAsync(ColourType colour, CancellationToken ct)
    {
        if (Mode is not GameMode.Manual)
        {
            return GameCommandResult.Conflict("Draws can only be offered in manual games.");
        }

        await _commandLock.WaitAsync(ct);
        try
        {
            var view = Game.CurrentView;
            if (view.Outcome is not null)
            {
                return GameCommandResult.Conflict("The game is over.");
            }

            if (colour != view.SideToMove)
            {
                return GameCommandResult.Invalid("Only the side to move can offer a draw.");
            }

            lock (_eventsLock)
            {
                if (_drawOfferedBy is not null)
                {
                    return GameCommandResult.Conflict("A draw offer is already waiting for a reply.");
                }

                _drawOfferedBy = colour;
            }

            Publish(GameEventDto.DrawOffer(colour));
            LastActivity = DateTimeOffset.UtcNow;
            return GameCommandResult.Ok;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public async Task<GameCommandResult> RespondToDrawOfferAsync(bool accept, CancellationToken ct)
    {
        await _commandLock.WaitAsync(ct);
        try
        {
            if (!TryClearDrawOffer())
            {
                return GameCommandResult.Conflict("There is no draw offer to reply to.");
            }

            LastActivity = DateTimeOffset.UtcNow;

            if (accept)
            {
                Game.TryEnd(new GameOutcome(GameOutcomeType.Draw, GameEndReason.Agreement));
                return GameCommandResult.Ok;
            }

            Publish(GameEventDto.DrawOffer(null));
            return GameCommandResult.Ok;
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public void Stop() => _lifetime.Cancel();

    private HumanPlayer HumanFor(ColourType colour)
    {
        var human = colour.IsWhite() ? _whiteHuman : _blackHuman;
        if (human is null)
        {
            throw new InvalidOperationException($"Game {Id} has no human player for {colour}.");
        }

        return human;
    }

    private bool TryClearDrawOffer()
    {
        lock (_eventsLock)
        {
            if (_drawOfferedBy is null)
            {
                return false;
            }

            _drawOfferedBy = null;
            return true;
        }
    }

    private void Publish(GameEventDto gameEvent)
    {
        lock (_eventsLock)
        {
            _events.Add(gameEvent);

            foreach (var subscriber in _subscribers)
            {
                subscriber.Writer.TryWrite(gameEvent);
            }
        }
    }

    private void SignalTurn()
    {
        lock (_eventsLock)
        {
            _nextTurn.TrySetResult();
            _nextTurn = NewTurnSignal();
        }
    }

    private void Complete()
    {
        lock (_eventsLock)
        {
            _isCompleted = true;
            CompletedAt = DateTimeOffset.UtcNow;

            foreach (var subscriber in _subscribers)
            {
                subscriber.Writer.TryComplete();
            }

            _subscribers.Clear();
        }
    }

    private static TaskCompletionSource NewTurnSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
