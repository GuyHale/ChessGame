using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;

namespace Chess.Library.Evaluators;

public class CheckmateEvaluator
{
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckEvaluator _checkEvaluator;

    public CheckmateEvaluator(LegalMovesStore legalMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _legalMovesStore = legalMovesStore;
        _checkEvaluator = checkEvaluator;
    }

    public bool IsCheckmate(ColourType colour)
    {
        // Legal moves first: getting them refreshes the attack cache that IsInCheck reads.
        return !_legalMovesStore.Get(colour).Any()
               && _checkEvaluator.IsInCheck(colour);
    }
}