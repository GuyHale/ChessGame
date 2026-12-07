using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveFinders;

public static class BishopMovementFinder
{
    private static readonly MovementDirectionType[] MovementDirectionTypes = Enum.GetValues<MovementDirectionType>();
    
    public static HashSet<BoardLocation> Find(PieceBoardLocation piece, Board board)
    {
        var opposite = piece.Piece.ColourType.ToOpposite();
        var set = new HashSet<BoardLocation>();
        
        foreach (var direction in MovementDirectionTypes)
        {
            FindMovesAlongAxis(piece, board, set, opposite, direction);
        }
        
        return set;
    }

    private static void FindMovesAlongAxis(PieceBoardLocation pieceBoardLocation,
        Board board,
        HashSet<BoardLocation> moves,
        ColourType opposingColour,
        MovementDirectionType direction)
    {
        BoardSquare square;

        (var nextRowIdx, var nextColIdx) 
            = NextSquareLocation(pieceBoardLocation.Location.RowIdx, pieceBoardLocation.Location.ColIdx, direction);
        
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
            MovementDirectionType.PositiveXPositiveY => (rowIdx + 1, colIdx + 1),
            MovementDirectionType.PositiveXNegativeY => (rowIdx + 1, colIdx - 1),
            MovementDirectionType.NegativeXPositiveY => (rowIdx - 1, colIdx + 1),
            MovementDirectionType.NegativeXNegativeY => (rowIdx - 1, colIdx + 1),
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
        };

    private enum MovementDirectionType
    {
        PositiveXPositiveY,
        PositiveXNegativeY,
        NegativeXPositiveY,
        NegativeXNegativeY
    }
}