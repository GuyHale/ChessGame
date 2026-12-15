namespace Chess.Library.Castling;

[Flags]
public enum CastleOptionType
{
    None = 0,
    Kingside = 1 << 0,
    Queenside = 1 << 1,
}
