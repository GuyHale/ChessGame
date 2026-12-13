using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Pieces;

namespace Chess.Library.Evaluators;

public static class InsufficientMaterialEvaluator
{
    public static bool IsDraw(Board board)
    {
        List<Piece> pieces = [];

        foreach (var square in board)
        {
            if (square.IsOccupied())
            {
                pieces.Add(square.Piece!);
            }
        }

        var whitePieces = pieces.Where(p => p.IsColour(ColourType.White)).ToList();
        var blackPieces = pieces.Where(p => p.IsColour(ColourType.Black)).ToList();
        
        return !IsWinningPossible(whitePieces)
            && !IsWinningPossible(blackPieces);
    }

    private static bool IsWinningPossible(List<Piece> pieces) => 
        pieces.Any(p => p.IsPawn() || p.IsQueen() || p.IsRook())
            || (pieces.Any(p => p.IsKnight()) && pieces.Any(p => p.IsBishop()));
}