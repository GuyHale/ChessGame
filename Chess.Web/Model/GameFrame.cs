namespace Chess.Web.Model;

/// <summary>A piece with an identity that persists between frames, so the board can animate it.</summary>
public sealed record PlacedPiece(int Id, PieceInfo Piece, Square Square);

/// <summary>One step of the game's evolution: the board after <see cref="Ply"/> half-moves.</summary>
public sealed record GameFrame(
    int Ply,
    IReadOnlyList<PlacedPiece> Pieces,
    MoveInfo? Move,
    IReadOnlyList<PlacedPiece> Removed)
{
    public string Notation => Move is null ? "" : MoveNotation.Format(this);

    /// <summary>The king that is in check after this move, if any.</summary>
    public Square? CheckedKing => Move is { IsCheck: true } move
        ? Pieces.FirstOrDefault(p => p.Piece == new PieceInfo(PieceKind.King, move.Colour.Opposite()))?.Square
        : null;
}

/// <summary>
/// Builds frames from positions and keeps piece identities stable across moves.
/// Identities are what let the board slide a piece instead of redrawing it.
/// </summary>
public static class GameFrameBuilder
{
    public static GameFrame Initial(Position position, ref int nextId)
    {
        var pieces = new List<PlacedPiece>();
        foreach (var (square, piece) in position.Occupied())
        {
            pieces.Add(new PlacedPiece(nextId++, piece, square));
        }
        return new GameFrame(0, pieces, null, []);
    }

    public static GameFrame Next(GameFrame previous, MoveInfo move, Position after, ref int nextId)
    {
        var unmatched = previous.Pieces.ToDictionary(p => p.Square);
        var result = new List<PlacedPiece>();
        var pending = new List<(Square Square, PieceInfo Piece)>();

        // The moved piece keeps its identity (even if it was promoted).
        if (unmatched.Remove(move.From, out var mover) && after[move.To] is { } landed)
        {
            result.Add(mover with { Square = move.To, Piece = landed });
        }

        foreach (var (square, piece) in after.Occupied())
        {
            if (square == move.To && result.Count > 0 && result[0].Square == move.To) continue;

            if (unmatched.TryGetValue(square, out var same) && same.Piece == piece && square != move.To)
            {
                unmatched.Remove(square);
                result.Add(same);
            }
            else
            {
                pending.Add((square, piece));
            }
        }

        // Anything else that moved (e.g. the rook when castling): match by piece, nearest first.
        foreach (var (square, piece) in pending)
        {
            var candidate = unmatched.Values
                .Where(p => p.Piece == piece)
                .OrderBy(p => Math.Abs(p.Square.File - square.File) + Math.Abs(p.Square.Rank - square.Rank))
                .FirstOrDefault();

            if (candidate is not null)
            {
                unmatched.Remove(candidate.Square);
                result.Add(candidate with { Square = square });
            }
            else
            {
                result.Add(new PlacedPiece(nextId++, piece, square));
            }
        }

        return new GameFrame(previous.Ply + 1, result, move, unmatched.Values.ToList());
    }
}

/// <summary>Short algebraic-style notation. No disambiguation; good enough for a move list.</summary>
public static class MoveNotation
{
    public static string Format(GameFrame frame)
    {
        var move = frame.Move!;
        var suffix = move.IsCheckmate ? "#" : move.IsCheck ? "+" : "";

        if (move.Piece.Kind == PieceKind.King && Math.Abs(move.To.File - move.From.File) == 2)
        {
            return (move.To.File > move.From.File ? "O-O" : "O-O-O") + suffix;
        }

        var captured = move.Captured is not null || frame.Removed.Count > 0;
        var promotedTo = frame.Pieces.FirstOrDefault(p => p.Square == move.To)?.Piece;
        var promotion = move.Piece.Kind == PieceKind.Pawn && promotedTo is { Kind: not PieceKind.Pawn } p
            ? "=" + p.Letter
            : "";

        var prefix = move.Piece.Kind == PieceKind.Pawn
            ? captured ? ((char)('a' + move.From.File)).ToString() : ""
            : move.Piece.Letter;

        return $"{prefix}{(captured ? "x" : "")}{move.To.Name}{promotion}{suffix}";
    }
}
