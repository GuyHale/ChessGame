using Chess.Library.Entities;
using Chess.Library.Movement.Stores;

namespace Chess.Library.Evaluators;

public class StalemateEvaluator
{
    private readonly LegalMovesStore _legalMovesStore;
    private readonly CheckEvaluator _checkEvaluator;

    public StalemateEvaluator(LegalMovesStore legalMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _legalMovesStore = legalMovesStore;
        _checkEvaluator = checkEvaluator;
    }

    /// <summary>
    /// Stalemate only applies to the side to move: it has no legal moves and is not in check.
    /// </summary>
    public bool IsStalemate(ColourType sideToMove)
        // Legal moves first: getting them refreshes the attack cache that IsInCheck reads.
        => !_legalMovesStore.Get(sideToMove).Any()
           && !_checkEvaluator.IsInCheck(sideToMove);
}
