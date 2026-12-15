using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.EnPassant;
using Chess.Library.Entities;
using Chess.Library.Evaluators;

namespace Chess.Library.Movement.Stores;

/// <summary>
/// Every legal move for a colour in one list: ordinary piece moves, castles and en passant captures,
/// each tagged with its <see cref="MoveKind"/>. A move is legal if, once applied, the mover's king is not in check.
/// </summary>
public class LegalMovesStore
{
    private readonly PossibleMovesStore _possibleMovesStore;
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly BoardStateMachine _boardStateMachine;
    private readonly CastleMoveGenerator _castleMoveGenerator;
    private readonly EnPassantEvaluator _enPassantEvaluator;

    public LegalMovesStore(BoardStateMachine boardStateMachine,
        PossibleMovesStore possibleMovesStore,
        CaptureMovesStore captureMovesStore,
        CheckEvaluator checkEvaluator,
        CastleMoveGenerator castleMoveGenerator,
        EnPassantEvaluator enPassantEvaluator)
    {
        _possibleMovesStore = possibleMovesStore;
        _captureMovesStore = captureMovesStore;
        _checkEvaluator = checkEvaluator;
        _boardStateMachine = boardStateMachine;
        _castleMoveGenerator = castleMoveGenerator;
        _enPassantEvaluator = enPassantEvaluator;
    }

    public Moves Get(ColourType colour)
    {
        // Refresh up front so callers can't get stale results from a board changed since the last refresh.
        _possibleMovesStore.Refresh();
        _captureMovesStore.Refresh();

        var candidates = _possibleMovesStore.Get(colour);
        candidates.UnionWith(_castleMoveGenerator.Generate(colour));
        candidates.UnionWith(_enPassantEvaluator.Generate(colour));

        return WhereLegal(colour, candidates);
    }

    private Moves WhereLegal(ColourType colourType, Moves moves)
    {
        var legalMoves = moves.Where(move => IsMoveLegal(move, colourType));

        return new Moves(legalMoves);
    }

    private bool IsMoveLegal(Move move, ColourType colour)
    {
        // Only undo a move that was actually made, otherwise Undo pops a real game move.
        if (!_boardStateMachine.TryMove(move, out var _))
        {
            return false;
        }

        try
        {
            // CheckEvaluator reads the store's cached moves, so they must reflect the trial position.
            _captureMovesStore.Refresh();
            return !_checkEvaluator.IsInCheck(colour);
        }
        finally
        {
            _boardStateMachine.Undo();
            _captureMovesStore.Refresh();
        }
    }
}
