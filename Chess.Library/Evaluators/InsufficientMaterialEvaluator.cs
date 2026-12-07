using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Evaluators;

public class InsufficientMaterialEvaluator
{
    private readonly Board _board;

    public InsufficientMaterialEvaluator(Board board)
    {
        _board = board;
    }

    public bool IsDraw()
    {
        List<Piece> pieces = [];

        foreach (var square in _board)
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

    private bool IsWinningPossible(List<Piece> pieces) => 
        pieces.Any(p => p.IsPawn() || p.IsQueen() || p.IsRook())
            || (pieces.Any(p => p.IsKnight()) && pieces.Any(p => p.IsBishop()));
}