using Chess.Library.Boards;
using Chess.Library.Entities;

namespace Chess.Library.Movement.Finders;

public static class QueenMovementFinder
{
    public static HashSet<BoardLocation> Find(BoardLocation location,
        ColourType colourType,
        Board board)
    {
        var rookMoves = RookMovementFinder.Find(location, colourType, board);
        var bishopMoves = BishopMovementFinder.Find(location, colourType, board);
        
        rookMoves.UnionWith(bishopMoves);

        return rookMoves;
    }
}