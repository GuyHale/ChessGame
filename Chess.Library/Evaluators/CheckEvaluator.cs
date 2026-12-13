using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Evaluators;

public record CheckEvaluator
{
    private readonly PossibleMovesStore _possibleMovesStore;

    public CheckEvaluator(PossibleMovesStore possibleMovesStore)
    {
        _possibleMovesStore = possibleMovesStore;
    }

    public bool IsInCheck(ColourType colour)
    {
        var kingPieceLocation = KingFinder.Find(_possibleMovesStore.Board, colour);

        var possibleMoves = _possibleMovesStore.Get(colour.ToOpposite());
        
        return possibleMoves.Any(move => move.End == kingPieceLocation);
    }
}