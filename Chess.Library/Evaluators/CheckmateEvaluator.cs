using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Evaluators;

public class CheckmateEvaluator
{
    private readonly LegalMovesStore _legalMovesesStore;
    private readonly CheckEvaluator _checkEvaluator;
    
    public CheckmateEvaluator(LegalMovesStore legalMovesesStore,
        CheckEvaluator checkEvaluator)
    {
        _legalMovesesStore = legalMovesesStore;
        _checkEvaluator = checkEvaluator;
    }
    
    public bool IsCheckmate(ColourType colour)
    {
        if (!_checkEvaluator.IsInCheck(colour))
        {
            return false;
        }
        
        return !_legalMovesesStore.Get(colour).Any();
    }
}