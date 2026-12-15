using Chess.Library.Boards;

namespace Chess.Library.Movement;

public readonly record struct Move(BoardLocation Start, BoardLocation End, MoveKind Kind = MoveKind.Normal)
{
    public int RowsMoved => Math.Abs(Start.RowIdx - End.RowIdx);
    public int ColsMoved => Math.Abs(Start.ColIdx - End.ColIdx);

    public bool IsCastle => Kind is MoveKind.CastleKingside or MoveKind.CastleQueenside;
}
