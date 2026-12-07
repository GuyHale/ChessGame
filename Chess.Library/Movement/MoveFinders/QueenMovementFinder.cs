using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveFinders;

public static class QueenMovementFinder
{
    public static HashSet<BoardLocation> Find(PieceBoardLocation pieceBoardLocation, Board board)
    {
        if (!pieceBoardLocation.Piece.IsQueen())
        {
            return [];
        }

        var rookMoves = RookMovementFinder.Find(pieceBoardLocation, board);
        var bishopMoves = BishopMovementFinder.Find(pieceBoardLocation, board);
        
        rookMoves.UnionWith(bishopMoves);

        return rookMoves;
    }
}