namespace Chess.Library.Movement;

/// <summary>
/// What applying a move does beyond moving one piece from Start to End.
/// Castling moves are expressed as the king's move; the rook follows automatically.
/// </summary>
public enum MoveKind
{
    Normal = 0,
    CastleKingside = 1,
    CastleQueenside = 2,
    EnPassant = 3,
    Promotion = 4,
}
