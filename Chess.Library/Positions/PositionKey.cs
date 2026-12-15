using System.Text;
using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Pieces;

namespace Chess.Library.Positions;

/// <summary>
/// Identifies a position for draw by repetition: the first four fields of FEN
/// (piece placement, side to move, castling rights, en passant square), e.g.
/// <c>rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq -</c>.
/// Pieces are compared by type and colour only, so swapping two knights gives the same key.
/// The en passant square is included only when a legal en passant capture exists, matching the
/// rule that positions differ only if the possible moves differ.
/// </summary>
public readonly record struct PositionKey(string Value)
{
    public static PositionKey From(Board board, PositionState state, bool enPassantCapturePossible)
    {
        var sb = new StringBuilder(64);

        for (var rowIdx = Board.Height - 1; rowIdx >= 0; rowIdx--)
        {
            var empty = 0;
            for (var colIdx = 0; colIdx < Board.Width; colIdx++)
            {
                var piece = board.GetPiece(rowIdx, colIdx);
                if (piece is null)
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                {
                    sb.Append(empty);
                    empty = 0;
                }

                sb.Append(ToFenChar(piece));
            }

            if (empty > 0)
            {
                sb.Append(empty);
            }

            if (rowIdx > 0)
            {
                sb.Append('/');
            }
        }

        sb.Append(' ').Append(state.SideToMove.IsWhite() ? 'w' : 'b');
        sb.Append(' ').Append(CastlingField(state.CastlingRights));
        sb.Append(' ').Append(enPassantCapturePossible && state.EnPassantTarget is { } target
            ? SquareName(target)
            : "-");

        return new PositionKey(sb.ToString());
    }

    public override string ToString() => Value;

    public static string SquareName(BoardLocation location)
        => $"{(char)('a' + location.ColIdx)}{location.RowIdx + 1}";

    private static char ToFenChar(Piece piece)
    {
        var c = piece.PieceType switch
        {
            PieceType.Pawn => 'p',
            PieceType.Knight => 'n',
            PieceType.Bishop => 'b',
            PieceType.Rook => 'r',
            PieceType.Queen => 'q',
            PieceType.King => 'k',
            _ => throw new ArgumentOutOfRangeException(nameof(piece), piece.PieceType, "Unknown piece type"),
        };

        return piece.ColourType.IsWhite() ? char.ToUpperInvariant(c) : c;
    }

    private static string CastlingField(CastlingRights rights)
    {
        var field = (rights.HasFlag(CastlingRights.WhiteKingside) ? "K" : "")
                    + (rights.HasFlag(CastlingRights.WhiteQueenside) ? "Q" : "")
                    + (rights.HasFlag(CastlingRights.BlackKingside) ? "k" : "")
                    + (rights.HasFlag(CastlingRights.BlackQueenside) ? "q" : "");
        return field.Length == 0 ? "-" : field;
    }
}
