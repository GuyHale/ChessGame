using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.Library.Promotion;

public static class PawnPromotion
{
    public static IReadOnlyList<PieceType> PieceTypes { get; } =
    [
        PieceType.Queen,
        PieceType.Rook,
        PieceType.Bishop,
        PieceType.Knight,
    ];

    public static int PromotionRowIdx(ColourType colourType) => colourType.IsWhite()
        ? Board.Height - 1
        : 0;

    public static bool IsPromotionSquare(BoardLocation location, ColourType colourType)
        => location.RowIdx == PromotionRowIdx(colourType);

    public static List<Move> ToPromotionMoves(BoardLocation start, BoardLocation end)
    {
        return PieceTypes
            .Select(pieceType => new Move(start, end, MoveKind.Promotion, pieceType))
            .ToList();
    }
}
