namespace Chess.Library.Castling;

[Flags]
public enum CastleOptionType
{
    None = 1 << 0,
    Kingside = 1 << 1,
    Queenside = 1 << 2,
}