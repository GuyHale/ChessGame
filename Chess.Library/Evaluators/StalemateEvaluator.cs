using Chess.Library.Entities;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Evaluators;

public class StalemateEvaluator
{
    private readonly AvailableMoveStore _availableAvailableMovesStore;
    private readonly CheckEvaluator _checkEvaluator;

    public StalemateEvaluator(AvailableMoveStore availableAvailableMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _availableAvailableMovesStore = availableAvailableMovesStore;
        _checkEvaluator = checkEvaluator;
    }
    
    public bool IsStalemate() => IsInStalemate(ColourType.White) 
                                 || IsInStalemate(ColourType.Black);

    public bool IsInStalemate(ColourType colourType)
        => _availableAvailableMovesStore.AvailableMoves(colourType).Count == 0
           && !_checkEvaluator.IsInCheck(colourType);
}