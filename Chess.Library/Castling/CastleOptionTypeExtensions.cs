namespace Chess.Library.Castling;

public static class CastleOptionTypeExtensions
{
    public static bool IsKingside(this CastleOptionType castleOptionType) => castleOptionType == CastleOptionType.Kingside;
}