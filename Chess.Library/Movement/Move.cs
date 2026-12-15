using Chess.Library.Boards;
using Chess.Library.Pieces;

namespace Chess.Library.Movement;

public readonly record struct Move(BoardLocation Start,
    BoardLocation End,
    MoveKind Kind = MoveKind.Normal,
    PieceType? PromoteTo = null)
{
    public int RowsMoved => Math.Abs(Start.RowIdx - End.RowIdx);
    public int ColsMoved => Math.Abs(Start.ColIdx - End.ColIdx);

    public bool IsCastle => Kind is MoveKind.CastleKingside or MoveKind.CastleQueenside;
    public bool IsPromotion => Kind is MoveKind.Promotion;
}
