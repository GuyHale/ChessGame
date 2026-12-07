using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveFinders;

public static class KingMovementFinder
{
    public static HashSet<BoardLocation> Find(PieceBoardLocation pieceBoardLocation,
        Board board)
    {
        var set = new HashSet<BoardLocation>();

        var curRowIdx = pieceBoardLocation.Location.RowIdx;
        var curColIdx = pieceBoardLocation.Location.ColIdx;
        
        var opposingColour = pieceBoardLocation.Piece.ColourType.ToOpposite();

        AddJump(curRowIdx + 1, curColIdx - 1, opposingColour, set, board, []);
        AddJump(curRowIdx + 1, curColIdx, opposingColour, set, board, []);
        AddJump(curRowIdx + 1, curColIdx + 1, opposingColour, set, board, []);
        AddJump(curRowIdx, curColIdx + 1, opposingColour, set, board, []);
        AddJump(curRowIdx - 1, curColIdx + 1, opposingColour, set, board, []);
        AddJump(curRowIdx - 1, curColIdx, opposingColour, set, board, []);
        AddJump(curRowIdx - 1, curColIdx - 1, opposingColour, set, board, []);
        AddJump(curRowIdx, curColIdx - 1, opposingColour, set, board, []);
        
        return set;
    }
    
    public static HashSet<BoardLocation> FindLocationsNotInCheck(PieceBoardLocation pieceBoardLocation,
        HashSet<BoardLocation> oppositionMoves,
        Board board)
    {
        var set = new HashSet<BoardLocation>();

        var curRowIdx = pieceBoardLocation.Location.RowIdx;
        var curColIdx = pieceBoardLocation.Location.ColIdx;
        
        var opposingColour = pieceBoardLocation.Piece.ColourType.ToOpposite();

        AddJump(curRowIdx + 1, curColIdx - 1, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx + 1, curColIdx, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx + 1, curColIdx + 1, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx, curColIdx + 1, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx - 1, curColIdx + 1, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx - 1, curColIdx, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx - 1, curColIdx - 1, opposingColour, set, board, oppositionMoves);
        AddJump(curRowIdx, curColIdx - 1, opposingColour, set, board, oppositionMoves);
        
        return set;
    }

    private static void AddJump(int rowIdx,
        int colIdx,
        ColourType opposingColour,
        HashSet<BoardLocation> moves,
        Board board,
        HashSet<BoardLocation> oppositionMoves)
    {
        var boardLocation = new BoardLocation(rowIdx, colIdx);
        
        if (!oppositionMoves.Contains(boardLocation)
            && board.TryGetSquare(rowIdx, colIdx, out var square)
            && (!square.IsOccupied() || square.IsOccupiedByColour(opposingColour)))
        {
            moves.Add(boardLocation);
        }
    }
}