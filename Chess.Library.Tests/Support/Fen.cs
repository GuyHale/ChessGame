using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Pieces;
using Chess.Library.Positions;

namespace Chess.Library.Tests.Support;

/// <summary>
/// Builds a board and position state from FEN, so test positions read like chess notation.
/// The fullmove number (sixth field) is ignored.
/// </summary>
public static class Fen
{
    public const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static (Board Board, PositionState State) Parse(string fen)
    {
        var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var board = new Board(true);
        var numbers = new Dictionary<(PieceType, ColourType), int>();

        var ranks = fields[0].Split('/');
        if (ranks.Length != Board.Height)
        {
            throw new ArgumentException($"Expected {Board.Height} ranks: {fen}", nameof(fen));
        }

        for (var i = 0; i < ranks.Length; i++)
        {
            var rowIdx = Board.Height - 1 - i;
            var colIdx = 0;
            foreach (var c in ranks[i])
            {
                if (char.IsDigit(c))
                {
                    colIdx += c - '0';
                    continue;
                }

                var colour = char.IsUpper(c) ? ColourType.White : ColourType.Black;
                var type = char.ToLowerInvariant(c) switch
                {
                    'p' => PieceType.Pawn,
                    'n' => PieceType.Knight,
                    'b' => PieceType.Bishop,
                    'r' => PieceType.Rook,
                    'q' => PieceType.Queen,
                    'k' => PieceType.King,
                    _ => throw new ArgumentException($"Unknown piece '{c}' in {fen}", nameof(fen)),
                };

                var number = numbers.GetValueOrDefault((type, colour));
                numbers[(type, colour)] = number + 1;

                board.Squares[rowIdx][colIdx].Piece = new Piece(type, colour, number);
                colIdx++;
            }
        }

        var side = fields.Length > 1 && fields[1] == "b" ? ColourType.Black : ColourType.White;
        var rights = CastlingRights.None;
        if (fields.Length > 2)
        {
            if (fields[2].Contains('K')) rights |= CastlingRights.WhiteKingside;
            if (fields[2].Contains('Q')) rights |= CastlingRights.WhiteQueenside;
            if (fields[2].Contains('k')) rights |= CastlingRights.BlackKingside;
            if (fields[2].Contains('q')) rights |= CastlingRights.BlackQueenside;
        }

        BoardLocation? enPassant = fields.Length > 3 && fields[3] != "-" ? Square(fields[3]) : null;
        var halfmoveClock = fields.Length > 4 ? int.Parse(fields[4]) : 0;

        return (board, new PositionState(side, rights, enPassant, halfmoveClock));
    }

    /// <summary>"e4" to a board location. Row 0 is rank 1, column 0 is the a-file.</summary>
    public static BoardLocation Square(string name) => new(name[1] - '1', name[0] - 'a');
}
