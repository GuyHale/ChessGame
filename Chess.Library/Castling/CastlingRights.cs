using Chess.Library.Boards;
using Chess.Library.Entities;

namespace Chess.Library.Castling;

/// <summary>
/// Which castles are still permitted, i.e. the relevant king and rook have never moved
/// (and the rook has not been captured on its home square). Whether a castle is
/// available right now also depends on the board; see CastlingOptionsEvaluator.
/// </summary>
[Flags]
public enum CastlingRights
{
    None = 0,
    WhiteKingside = 1 << 0,
    WhiteQueenside = 1 << 1,
    BlackKingside = 1 << 2,
    BlackQueenside = 1 << 3,
    All = WhiteKingside | WhiteQueenside | BlackKingside | BlackQueenside,
}

public static class CastlingRightsExtensions
{
    public static CastlingRights For(ColourType colour, CastleOptionType side) => (colour, side) switch
    {
        (ColourType.White, CastleOptionType.Kingside) => CastlingRights.WhiteKingside,
        (ColourType.White, CastleOptionType.Queenside) => CastlingRights.WhiteQueenside,
        (ColourType.Black, CastleOptionType.Kingside) => CastlingRights.BlackKingside,
        (ColourType.Black, CastleOptionType.Queenside) => CastlingRights.BlackQueenside,
        _ => CastlingRights.None,
    };

    public static CastlingRights ForColour(ColourType colour)
        => For(colour, CastleOptionType.Kingside) | For(colour, CastleOptionType.Queenside);

    /// <summary>
    /// The right that is lost when anything moves from, or onto, this square: a rook's home corner.
    /// </summary>
    public static CastlingRights ForRookHomeSquare(BoardLocation location)
    {
        foreach (var colour in new[] { ColourType.White, ColourType.Black })
        {
            foreach (var side in new[] { CastleOptionType.Kingside, CastleOptionType.Queenside })
            {
                if (location == CastlingSquares.RookStart(colour, side))
                {
                    return For(colour, side);
                }
            }
        }

        return CastlingRights.None;
    }

    public static bool Has(this CastlingRights rights, ColourType colour, CastleOptionType side)
        => (rights & For(colour, side)) != CastlingRights.None;
}
