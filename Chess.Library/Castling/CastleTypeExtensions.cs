namespace Chess.Library.Castling;

public static class CastleTypeExtensions
{
    public static bool IsKingside(this CastleType castleType) => castleType is CastleType.Kingside;
}