namespace Chess.Web.Model;

// UI-side chess model. Deliberately independent of Chess.Library so the
// front end only depends on what comes over the wire.

public enum PieceKind { Pawn, Knight, Bishop, Rook, Queen, King }

public enum PieceColour { White, Black }

public static class PieceColourExtensions
{
    public static PieceColour Opposite(this PieceColour colour)
        => colour == PieceColour.White ? PieceColour.Black : PieceColour.White;
}

public readonly record struct PieceInfo(PieceKind Kind, PieceColour Colour)
{
    public int Value => Kind switch
    {
        PieceKind.Pawn => 1,
        PieceKind.Knight or PieceKind.Bishop => 3,
        PieceKind.Rook => 5,
        PieceKind.Queen => 9,
        _ => 0
    };

    public string Letter => Kind switch
    {
        PieceKind.Knight => "N",
        PieceKind.Bishop => "B",
        PieceKind.Rook => "R",
        PieceKind.Queen => "Q",
        PieceKind.King => "K",
        _ => ""
    };
}

/// <summary>File 0..7 = a..h, Rank 0..7 = 1..8. Matches the library's ColIdx/RowIdx.</summary>
public readonly record struct Square(int File, int Rank)
{
    public int Index => Rank * 8 + File;
    public bool IsValid => File is >= 0 and < 8 && Rank is >= 0 and < 8;

    /// <summary>a1 is a dark square.</summary>
    public bool IsDark => (File + Rank) % 2 == 0;

    public string Name => $"{(char)('a' + File)}{Rank + 1}";

    public static Square FromIndex(int index) => new(index % 8, index / 8);

    public static Square Parse(string name) => new(name[0] - 'a', name[1] - '1');

    public override string ToString() => Name;
}

/// <summary>Immutable snapshot of which piece stands on which square.</summary>
public sealed class Position
{
    private readonly PieceInfo?[] _squares;

    public Position(PieceInfo?[] squares)
    {
        if (squares.Length != 64)
        {
            throw new ArgumentException("A position needs 64 squares.", nameof(squares));
        }

        _squares = squares;
    }

    public PieceInfo? this[Square square] => _squares[square.Index];

    public IEnumerable<(Square Square, PieceInfo Piece)> Occupied()
    {
        for (var i = 0; i < 64; i++)
        {
            if (_squares[i] is { } piece)
            {
                yield return (Square.FromIndex(i), piece);
            }
        }
    }

    public PieceInfo?[] ToArray() => (PieceInfo?[])_squares.Clone();

    public static Position Standard()
    {
        var squares = new PieceInfo?[64];
        PieceKind[] backRank =
        [
            PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen,
            PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook
        ];
        for (var file = 0; file < 8; file++)
        {
            squares[new Square(file, 0).Index] = new PieceInfo(backRank[file], PieceColour.White);
            squares[new Square(file, 1).Index] = new PieceInfo(PieceKind.Pawn, PieceColour.White);
            squares[new Square(file, 6).Index] = new PieceInfo(PieceKind.Pawn, PieceColour.Black);
            squares[new Square(file, 7).Index] = new PieceInfo(backRank[file], PieceColour.Black);
        }
        return new Position(squares);
    }

    /// <summary>
    /// Applies a from/to move, including the side effects of castling, en passant and promotion (to a queen).
    /// Only used when the server doesn't send the position after a move, and by the demo replay.
    /// </summary>
    public Position Apply(Square from, Square to, out PieceInfo? captured)
    {
        var squares = ToArray();
        var piece = squares[from.Index] ?? throw new InvalidOperationException($"No piece on {from}.");
        captured = squares[to.Index];

        squares[from.Index] = null;

        if (piece.Kind == PieceKind.King && Math.Abs(to.File - from.File) == 2)
        {
            var kingSide = to.File > from.File;
            var rookFrom = new Square(kingSide ? 7 : 0, from.Rank);
            var rookTo = new Square(kingSide ? 5 : 3, from.Rank);
            squares[rookTo.Index] = squares[rookFrom.Index];
            squares[rookFrom.Index] = null;
        }

        if (piece.Kind == PieceKind.Pawn && from.File != to.File && captured is null)
        {
            var passed = new Square(to.File, from.Rank);
            captured = squares[passed.Index];
            squares[passed.Index] = null;
        }

        if (piece.Kind == PieceKind.Pawn && to.Rank is 0 or 7)
        {
            piece = piece with { Kind = PieceKind.Queen };
        }

        squares[to.Index] = piece;
        return new Position(squares);
    }
}

/// <summary>A single move as the UI understands it.</summary>
public sealed record MoveInfo(
    string PlayerName,
    PieceColour Colour,
    PieceInfo Piece,
    Square From,
    Square To,
    PieceInfo? Captured,
    bool IsCheck,
    bool IsCheckmate = false);

public enum GameMode { Random, Manual }

/// <summary>A legal move offered by the API. Promotions come as one option per piece.</summary>
public sealed record MoveOption(Square From, Square To, PieceKind? PromoteTo);

/// <summary>The API's view of a game between moves.</summary>
public sealed record GameStateInfo(
    Guid GameId,
    GameMode Mode,
    int Ply,
    PieceColour SideToMove,
    IReadOnlyList<MoveOption> LegalMoves,
    bool IsCheck,
    bool IsOver,
    PieceColour? DrawOfferedBy);
