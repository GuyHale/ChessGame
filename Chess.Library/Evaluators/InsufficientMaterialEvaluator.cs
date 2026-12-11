using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Evaluators;

public class InsufficientMaterialEvaluator
{
    // Each move produces a new Board, so read the current one from the store rather than keeping the first.
    private readonly AvailableMoveStore _availableMoveStore;

    public InsufficientMaterialEvaluator(AvailableMoveStore availableMoveStore)
    {
        _availableMoveStore = availableMoveStore;
    }

    public bool IsDraw()
    {
        List<Piece> pieces = [];

        foreach (var square in _availableMoveStore.Board)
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