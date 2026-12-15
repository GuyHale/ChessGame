using System.Runtime.CompilerServices;
using System.Text.Json;
using Chess.GamesApi.Entities;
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
    private readonly PossibleMovesStore _possibleMovesStore;
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckmateEvaluator _checkmateEvaluator;
    private readonly StalemateEvaluator _stalemateEvaluator;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly DrawByRepetitionEvaluator _drawByRepetitionEvaluator;
    private readonly FiftyMoveRuleEvaluator _fiftyMoveRuleEvaluator;
    private readonly BoardStateMachine _boardStateMachine;
    private readonly TurnEngine _turnEngine;
    private readonly object _readTurnsLockObj = new();

    public StandardChessGame()
    {
        White = new("Bod", ColourType.White);
        Black = new("Wood", ColourType.Black);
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
        _checkmateEvaluator = new(_legalMovesStore, _checkEvaluator);
        _stalemateEvaluator = new(_legalMovesStore, _checkEvaluator);
        _drawByRepetitionEvaluator = new();
        _fiftyMoveRuleEvaluator = new(_boardStateMachine);
        _turnEngine = new(_boardStateMachine);
    }

    public Board Board { get; private set; }
    public Player White { get; init; }
    public Player Black { get; init; }
    private readonly List<TurnSnapshot> _turns = [];

    public List<TurnSnapshot> Turns
    {
        get
        {
            lock (_readTurnsLockObj)
            {
                return _turns.ToList();
            }
        }
    }

    public async IAsyncEnumerable<TurnSnapshot> Play([EnumeratorCancellation] CancellationToken ct)
    {
        _drawByRepetitionEvaluator.ProcessPosition(CurrentPositionKey());

        while (IsInProgress() && !ct.IsCancellationRequested)
        {
            var colourToPlay = _boardStateMachine.State.SideToMove;
            var playing = Playing(colourToPlay);

            // Castles and en passant captures are ordinary entries in the legal move list.
            var moves = _legalMovesStore.Get(colourToPlay).ToList();
            var move = moves[Random.Shared.Next(moves.Count)];
            var turnSnapshot = _turnEngine.Execute(playing, Board, move);

            _possibleMovesStore.Refresh();
            _captureMovesStore.Refresh();

            // The halfmove clock resets on a pawn move or capture, after which no earlier position can recur.
            var isIrreversible = _boardStateMachine.State.HalfmoveClock == 0;
            _drawByRepetitionEvaluator.ProcessPosition(CurrentPositionKey(), isIrreversible);

            yield return turnSnapshot;

            lock (_readTurnsLockObj)
            {
                _turns.Add(turnSnapshot);
                Console.WriteLine("Turn number {0}, Player: {1}, Details {2}", _turns.Count, playing, JsonSerializer.Serialize(turnSnapshot.Turn.Move));
            }

            if (turnSnapshot.Turn.CapturedPiece is not null)
            {
                Console.WriteLine("Player: {0}, Captured {1}", playing, turnSnapshot.Turn.CapturedPiece);
            }

            var opponent = _boardStateMachine.State.SideToMove;
            if (_checkEvaluator.IsInCheck(opponent))
            {
                Console.WriteLine("Player: {0}, is in check", Playing(opponent));
            }

            await Task.Delay(50, ct);
        }

        if (ct.IsCancellationRequested)
        {
            throw new OperationCanceledException();
        }

        var gameProgression = GameProgression();
        Console.WriteLine("Conclusion: {0}", gameProgression.OutcomeType);
    }

    private PositionKey CurrentPositionKey()
    {
        var state = _boardStateMachine.State;
        var enPassantCapturePossible = state.EnPassantTarget is not null
            && _legalMovesStore.Get(state.SideToMove).Any(move => move.Kind is MoveKind.EnPassant);

        return PositionKey.From(Board, state, enPassantCapturePossible);
    }

    private bool IsInProgress()
    {
        return GameProgression().StateType is GameStateType.InProgress;
    }

    private (GameStateType StateType, GameOutcomeType OutcomeType) GameProgression()
    {
        var sideToMove = _boardStateMachine.State.SideToMove;

        if (_checkmateEvaluator.IsCheckmate(sideToMove))
        {
            return (GameStateType.Complete, sideToMove.IsWhite() ? GameOutcomeType.BlackWin : GameOutcomeType.WhiteWin);
        }

        if (_stalemateEvaluator.IsStalemate(sideToMove)
            || InsufficientMaterialEvaluator.IsDraw(Board)
            || _drawByRepetitionEvaluator.Matches()
            || _fiftyMoveRuleEvaluator.IsDraw())
        {
            return (GameStateType.Complete, GameOutcomeType.Draw);
        }

        return (GameStateType.InProgress, GameOutcomeType.None);
    }

    private Player Playing(ColourType colourType)
        => colourType.IsWhite() ? White : Black;
}
