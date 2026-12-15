using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Castling;

/// <summary>
/// The fixed squares involved in standard castling. Row 0 is White's back rank, column 0 is the a-file.
/// </summary>
public static class CastlingSquares
{
    private const int KingStartColIdx = 4;

    public static int HomeRow(ColourType colour) => colour.IsWhite() ? 0 : Board.Height - 1;

    public static BoardLocation KingStart(ColourType colour) => new(HomeRow(colour), KingStartColIdx);

    public static BoardLocation KingEnd(ColourType colour, CastleOptionType side)
        => new(HomeRow(colour), side.IsKingside() ? Board.Width - 2 : 2);

    public static BoardLocation RookStart(ColourType colour, CastleOptionType side)
        => new(HomeRow(colour), side.IsKingside() ? Board.Width - 1 : 0);

    public static BoardLocation RookEnd(ColourType colour, CastleOptionType side)
        => new(HomeRow(colour), side.IsKingside() ? Board.Width - 3 : 3);

    public static CastleOptionType Side(MoveKind kind) => kind switch
    {
        MoveKind.CastleKingside => CastleOptionType.Kingside,
        MoveKind.CastleQueenside => CastleOptionType.Queenside,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a castling move"),
    };

    public static MoveKind Kind(CastleOptionType side) => side switch
    {
        CastleOptionType.Kingside => MoveKind.CastleKingside,
        CastleOptionType.Queenside => MoveKind.CastleQueenside,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Not a single castling side"),
    };
}
