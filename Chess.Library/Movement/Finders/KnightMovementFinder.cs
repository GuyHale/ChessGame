using Chess.Library.Boards;
using Chess.Library.Entities;

namespace Chess.Library.Movement.Finders;

public static class KnightMovementFinder
{
    public static HashSet<BoardLocation> Find(BoardLocation location,
        ColourType colourType,
        Board board)
    {
        var set = new HashSet<BoardLocation>();

        var curRowIdx = location.RowIdx;
        var curColIdx = location.ColIdx;
        
        var opposingColour = colourType.ToOpposite();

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