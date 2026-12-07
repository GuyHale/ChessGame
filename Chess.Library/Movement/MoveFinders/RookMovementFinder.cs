using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveFinders;

public static class RookMovementFinder
{
    private static readonly MovementDirectionType[] MovementDirectionTypes 
        = Enum.GetValues<MovementDirectionType>();
    
    public static HashSet<BoardLocation> Find(PieceBoardLocation piece, Board board)
    {
        var opposite = piece.Piece.ColourType.ToOpposite();
        var set = new HashSet<BoardLocation>();
        
        foreach (var direction in MovementDirectionTypes)
        {
            FindMovesAlongAxis(piece.Location, board, set, opposite, direction);
        }
        
        return set;
    }

    private static void FindMovesAlongAxis(BoardLocation location,
        Board board,
        HashSet<BoardLocation> moves,
        ColourType opposingColour,
        MovementDirectionType direction)
    {
        BoardSquare square;

        (var nextRowIdx, var nextColIdx) 
            = NextSquareLocation(location.RowIdx, location.ColIdx, direction);
        
        while (board.TryGetUnoccupiedSquare(nextRowIdx, nextColIdx, out square))
        {
            moves.Add(new BoardLocation(nextRowIdx, nextColIdx));
            (nextRowIdx, nextColIdx) = NextSquareLocation(nextRowIdx, nextColIdx, direction);
        }

        if (square is not null && square.IsOccupiedByColour(opposingColour))
        {
            moves.Add(new BoardLocation(nextRowIdx, nextColIdx));
        }
    }

    private static (int RowIdx, int ColIdx) NextSquareLocation(int rowIdx, int colIdx, MovementDirectionType direction) =>
        direction switch
        {
            MovementDirectionType.PositiveXAxis => (rowIdx, colIdx + 1),
            MovementDirectionType.PositiveYAxis => (rowIdx + 1, colIdx),
            MovementDirectionType.NegativeXAxis => (rowIdx, colIdx - 1),
            MovementDirectionType.NegativeYAxis => (rowIdx - 1, colIdx),
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
        };
    
    private enum MovementDirectionType
    {
        PositiveXAxis,
        NegativeXAxis,
        PositiveYAxis,
        NegativeYAxis,
    }
}