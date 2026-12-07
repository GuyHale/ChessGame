using Chess.Library.Entities;
using Chess.Library.Location;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Evaluators;

public record CheckEvaluator
{
    private readonly BoardLocationsUnderAttackStore _boardLocationsUnderThreatStore;

    public CheckEvaluator(BoardLocationsUnderAttackStore boardLocationsUnderThreatStore)
    {
        _boardLocationsUnderThreatStore = boardLocationsUnderThreatStore;
    }

    public bool IsInCheck(ColourType colour)
    {
        var kingPieceLocation = KingFinder.Find(_boardLocationsUnderThreatStore.Board, colour);

        if (!_boardLocationsUnderThreatStore.TryGetSquares(colour.ToOpposite(), out var attackingThreat))
        {
            throw new Exception("Opposition has no attacking threat.");
        }
        return attackingThreat.Contains(kingPieceLocation);
    }
}