using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveFinders;

public static class KnightMovementFinder
{
    public static HashSet<BoardLocation> Find(PieceBoardLocation pieceBoardLocation, Board board)
    {
        var set = new HashSet<BoardLocation>();

        var curRowIdx = pieceBoardLocation.Location.RowIdx;
        var curColIdx = pieceBoardLocation.Location.ColIdx;
        
        var opposingColour = pieceBoardLocation.Piece.ColourType.ToOpposite();

        AddJump(curRowIdx + 2, curColIdx + 1, opposingColour, set, board);
        AddJump(curRowIdx + 2, curColIdx - 1, opposingColour, set, board);
        AddJump(curRowIdx - 2, curColIdx + 1, opposingColour, set, board);
        AddJump(curRowIdx - 2, curColIdx - 1, opposingColour, set, board);
        
        AddJump(curRowIdx + 1, curColIdx + 2, opposingColour, set, board);
        AddJump(curRowIdx - 1, curColIdx + 2, opposingColour, set, board);
        AddJump(curRowIdx + 1, curColIdx - 2, opposingColour, set, board);
        AddJump(curRowIdx - 1, curColIdx - 2, opposingColour, set, board);
        
        return set;
    }

    private static void AddJump(int rowIdx, int colIdx, ColourType opposingColour, HashSet<BoardLocation> moves, Board board)
    {
        if (board.TryGetSquare(rowIdx, colIdx, out var square)
            && (!square.IsOccupied() || square.IsOccupiedByColour(opposingColour)))
        {
            moves.Add(new BoardLocation(rowIdx, colIdx));
        }
    }
}