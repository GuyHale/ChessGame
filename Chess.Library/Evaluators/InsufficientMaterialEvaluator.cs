using Chess.Library.Boards;
using Chess.Library.Pieces;

namespace Chess.Library.Evaluators;

public static class InsufficientMaterialEvaluator
{
    // A draw only when no sequence of legal moves can end in checkmate:
    // king v king, king and one minor piece v king, or only bishops left, all on one square colour.
    // Positions such as K+N+N v K or K+N v K+N are not drawn, because a mate is still possible.
    public static bool IsDraw(Board board)
    {
        List<BoardSquare> minorPieceSquares = [];

        foreach (var square in board)
        {
            if (!square.IsOccupied() || square.Piece!.IsKing())
            {
                continue;
            }

            if (square.Piece.IsPawn() || square.Piece.IsRook() || square.Piece.IsQueen())
            {
                return false;
            }

            minorPieceSquares.Add(square);
        }

        if (minorPieceSquares.Count <= 1)
        {
            return true;
        }

        return AreBishopsOnOneSquareColour(minorPieceSquares);
    }

    private static bool AreBishopsOnOneSquareColour(List<BoardSquare> minorPieceSquares)
    {
        if (!minorPieceSquares.All(square => square.Piece!.IsBishop()))
        {
            return false;
        }

        var squareColour = minorPieceSquares[0].ColourType;
        return minorPieceSquares.All(square => square.ColourType == squareColour);
    }
}
