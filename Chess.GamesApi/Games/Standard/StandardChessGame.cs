using System.Runtime.CompilerServices;
using Chess.GamesApi.Entities;
using Chess.GamesApi.Games.Players;
using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.EnPassant;
using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Positions;
using Chess.Library.Turns;

namespace Chess.GamesApi.Games.Standard;

public class StandardChessGame
{
    private readonly IPlayer _whitePlayer;
    private readonly IPlayer _blackPlayer;
    private readonly PossibleMovesStore _possibleMovesStore;
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly DrawByRepetitionEvaluator _drawByRepetitionEvaluator;
    private readonly FiftyMoveRuleEvaluator _fiftyMoveRuleEvaluator;
    private readonly BoardStateMachine _boardStateMachine;
    private readonly TurnEngine _turnEngine;
    private readonly CancellationTokenSource _endedExternally = new();
    private readonly object _outcomeLock = new();

    private GameOutcome? _outcome;
    private GameView _currentView;

    public StandardChessGame(IPlayer whitePlayer, IPlayer blackPlayer)
    {
        _whitePlayer = whitePlayer;
        _blackPlayer = blackPlayer;
        White = new(whitePlayer.Name, ColourType.White);
        Black = new(blackPlayer.Name, ColourType.Black);
        Board = new(true);
        StandardChessGameBoardInitialiser.Initialise(Board);

        _boardStateMachine = new(Board);
        _possibleMovesStore = new PossibleMovesStore(Board);
        _captureMovesStore = new CaptureMovesStore(Board);
        _checkEvaluator = new(_captureMovesStore);
        var castlingOptionsEvaluator = new CastlingOptionsEvaluator(Board, _boardStateMachine, _captureMovesStore, _checkEvaluator);
        var castleMoveGenerator = new CastleMoveGenerator(castlingOptionsEvaluator);
        var enPassantEvaluator = new EnPassantEvaluator(Board, _boardStateMachine);
        _legalMovesStore = new(_boardStateMachine, _possibleMovesStore, _captureMovesStore, _checkEvaluator,
            castleMoveGenerator, enPassantEvaluator);
        _drawByRepetitionEvaluator = new();
        _fiftyMoveRuleEvaluator = new(_boardStateMachine);
        _turnEngine = new(_boardStateMachine);

        _currentView = BuildView(0, isIrreversible: false);
    }

    private Board Board { get; }
    public Player White { get; }
    public Player Black { get; }

    public GameView CurrentView
    {
        get
        {
            lock (_outcomeLock)
            {
                return _currentView;
            }
        }
    }

    public GameOutcome? Outcome
    {
        get
        {
            lock (_outcomeLock)
            {
                return _outcome;
            }
        }
    }

    public async IAsyncEnumerable<PlayedTurn> Play([EnumeratorCancellation] CancellationToken ct)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(ct, _endedExternally.Token);

        while (Outcome is null && !stopping.IsCancellationRequested)
        {
            var view = CurrentView;
            var player = view.SideToMove.IsWhite() ? _whitePlayer : _blackPlayer;

            Move move;
            try
            {
                move = await player.ChooseMoveAsync(view, stopping.Token);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                break;
            }

            // Only moves from the legal list are played; anything else is ignored and the player asked again.
            if (!view.LegalMoves.Contains(move))
            {
                continue;
            }

            var turnSnapshot = _turnEngine.Execute(Playing(view.SideToMove), Board, move);

            _possibleMovesStore.Refresh();
            _captureMovesStore.Refresh();

            // The halfmove clock resets on a pawn move or capture, after which no earlier position can recur.
            var isIrreversible = _boardStateMachine.State.HalfmoveClock == 0;
            var nextView = BuildView(view.Ply + 1, isIrreversible);

            yield return new PlayedTurn(turnSnapshot,
                nextView.IsCheck,
                nextView.Outcome?.Reason is GameEndReason.Checkmate);
        }

        ct.ThrowIfCancellationRequested();
    }

    // Ends the game from outside the loop, e.g. by resignation or agreement. Any move being awaited is cancelled.
    public bool TryEnd(GameOutcome outcome)
    {
        lock (_outcomeLock)
        {
            if (_outcome is not null)
            {
                return false;
            }

            _outcome = outcome;
            _currentView = _currentView with { Outcome = outcome };
        }

        _endedExternally.Cancel();
        return true;
    }

    // Generates the legal moves once and derives everything else from them.
    private GameView BuildView(int ply, bool isIrreversible)
    {
        var state = _boardStateMachine.State;
        var legalMoves = _legalMovesStore.Get(state.SideToMove).ToList();
        var isCheck = _checkEvaluator.IsInCheck(state.SideToMove);

        var enPassantCapturePossible = legalMoves.Any(move => move.Kind is MoveKind.EnPassant);
        _drawByRepetitionEvaluator.ProcessPosition(PositionKey.From(Board, state, enPassantCapturePossible), isIrreversible);

        var evaluatedOutcome = EvaluateOutcome(state.SideToMove, legalMoves.Count == 0, isCheck);

        lock (_outcomeLock)
        {
            _outcome ??= evaluatedOutcome;
            _currentView = new GameView(ply, state.SideToMove, new BoardSnapshot(Board), legalMoves, isCheck, _outcome);
            return _currentView;
        }
    }

    private GameOutcome? EvaluateOutcome(ColourType sideToMove, bool hasNoLegalMoves, bool isInCheck)
    {
        if (hasNoLegalMoves)
        {
            return isInCheck
                ? new GameOutcome(sideToMove.IsWhite() ? GameOutcomeType.BlackWin : GameOutcomeType.WhiteWin, GameEndReason.Checkmate)
                : new GameOutcome(GameOutcomeType.Draw, GameEndReason.Stalemate);
        }

        if (InsufficientMaterialEvaluator.IsDraw(Board))
        {
            return new GameOutcome(GameOutcomeType.Draw, GameEndReason.InsufficientMaterial);
        }

        if (_drawByRepetitionEvaluator.Matches())
        {
            return new GameOutcome(GameOutcomeType.Draw, GameEndReason.Repetition);
        }

        if (_fiftyMoveRuleEvaluator.IsDraw())
        {
            return new GameOutcome(GameOutcomeType.Draw, GameEndReason.FiftyMoveRule);
        }

        return null;
    }

    private Player Playing(ColourType colourType)
        => colourType.IsWhite() ? White : Black;
}
