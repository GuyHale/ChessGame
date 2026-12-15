using Chess.Library.Boards;
using Chess.Library.Entities;

namespace Chess.Library.Movement.Finders;

public static class PawnMovementFinder
{
    public static HashSet<BoardLocation> FindCaptures(BoardLocation location,
        ColourType colour,
        Board board)
    {
        var nextRowIdx = location.RowIdx + (colour.IsWhite() ? 1 : -1);
        var locations = new HashSet<BoardLocation>();

        if (board.TryGetSquare(nextRowIdx, location.ColIdx + 1, out var square))
        {
            locations.Add(new BoardLocation(square.RowIdx, square.ColIdx));
        }
        if (board.TryGetSquare(nextRowIdx, location.ColIdx - 1, out square))
        {
            locations.Add(new BoardLocation(square.RowIdx, square.ColIdx));
        }
        
        return locations;
    }
    
    public static HashSet<BoardLocation> Find(BoardLocation location,
        ColourType colourType,
        Board board)
    {
        var colour = colourType;
        
        var nextRowIdx = location.RowIdx + (colour.IsWhite() ? 1 : -1);

        var movesSet = new HashSet<BoardLocation>();

        AddForwardMoves(location, board, nextRowIdx, movesSet, colour);
        AddTakingMoves(location, board, colour, nextRowIdx, movesSet);
        
        return movesSet;
    }

    private static void AddForwardMoves(BoardLocation location, Board board, int nextRowIdx, HashSet<BoardLocation> movesSet,
        ColourType colour)
    {
        bool hasMoved = location.RowIdx != (colour.IsWhite() ? 1 : Board.Height - 2);
        
        if (board.TryGetUnoccupiedSquare(nextRowIdx, location.ColIdx, out var _))
        {
            movesSet.Add(new BoardLocation(nextRowIdx, location.ColIdx));

            if (!hasMoved)
            {
                var nextNextRowIdx = nextRowIdx + (colour.IsWhite() ? 1 : -1);

                AddSquareIfUnoccupied(board, nextNextRowIdx, location.ColIdx, movesSet);
            }
        }
    }
    
    private static void AddTakingMoves(BoardLocation location, Board board, ColourType colourType,
        int nextRowIdx, HashSet<BoardLocation> movesSet)
    {
        var takeColIdx1 = location.ColIdx + 1;
        var takeColIdx2 = location.ColIdx - 1;
        
        AddSquareIfOccupiedByOpposingColour(board, colourType, nextRowIdx, takeColIdx1, movesSet);
        AddSquareIfOccupiedByOpposingColour(board, colourType, nextRowIdx, takeColIdx2, movesSet);
    }

    private static void AddSquareIfOccupiedByOpposingColour(Board board, ColourType colourType, int rowIdx, int colIdx, HashSet<BoardLocation> movesSet)
    {
        var opposingColour = colourType.ToOpposite();
        
        if (board.TryGetSquare(rowIdx, colIdx, out var square)
            && square.IsOccupiedByColour(opposingColour))
        {
            movesSet.Add(new BoardLocation(rowIdx, colIdx));
        }
    }
    
    private static void AddSquareIfUnoccupied(Board board, int rowIdx, int colIdx, HashSet<BoardLocation> movesSet)
    {
        if (board.TryGetUnoccupiedSquare(rowIdx, colIdx, out var _))
        {
            movesSet.Add(new BoardLocation(rowIdx, colIdx));
        }
    }
}