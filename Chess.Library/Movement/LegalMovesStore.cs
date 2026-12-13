using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Evaluators;

namespace Chess.Library.Movement;

public class LegalMovesStore
{
    private readonly PossibleMovesStore _possibleMovesStore;
    private readonly CheckEvaluator _checkEvaluator;
    private readonly BoardStateMachine _boardStateMachine;

    public LegalMovesStore(BoardStateMachine boardStateMachine,
        PossibleMovesStore possibleMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _possibleMovesStore = possibleMovesStore;
        _checkEvaluator = checkEvaluator;
        _boardStateMachine = boardStateMachine;
    }
    
    public Moves Get(ColourType colour)
    {
        var possibleMoves = _possibleMovesStore.Get(colour);
        return WhereLegal(colour, possibleMoves);
    }
    

    private Moves WhereLegal(ColourType colourType, Moves moves)
    {
        var legalMoves = moves.Where(move => IsMoveLegal(move, colourType));
        
        return new Moves(legalMoves);
    }

    private bool IsMoveLegal(Move move, ColourType colour)
    {
        try
        {
            return _boardStateMachine.TryMove(move, out var _)
                && !_checkEvaluator.IsInCheck(colour);
        }
        finally
        {
            _boardStateMachine.Undo();
        }
    }
}