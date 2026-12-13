using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Evaluators;

public class StalemateEvaluator
{
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckEvaluator _checkEvaluator;

    public StalemateEvaluator(LegalMovesStore logalMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _legalMovesStore = logalMovesStore;
        _checkEvaluator = checkEvaluator;
    }
    
    public bool IsStalemate() => IsInStalemate(ColourType.White) 
                                 || IsInStalemate(ColourType.Black);

    public bool IsInStalemate(ColourType colourType)
        => !_legalMovesStore.Get(colourType).Any()
           && !_checkEvaluator.IsInCheck(colourType);
}