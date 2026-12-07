using Chess.Library.Entities;
using Chess.Library.Entities.Pieces;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Evaluators;

public class CheckmateEvaluator
{
    private readonly AvailableMoveStore _availableMovesStore;
    private readonly CheckEvaluator _checkEvaluator;
    
    public CheckmateEvaluator(AvailableMoveStore availableMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _availableMovesStore = availableMovesStore;
        _checkEvaluator = checkEvaluator;
    }
    
    public bool IsCheckmate(ColourType colour)
    {
        if (!_checkEvaluator.IsInCheck(colour))
        {
            return false;
        }
        
        var kingMoves = _availableMovesStore.AvailablePieceMoves(colour, PieceType.King)
            .SelectMany(x => x.Value)
            .ToList();
        
        return kingMoves.Count == 0;
    }
}