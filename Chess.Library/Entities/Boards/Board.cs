using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Entities.Boards;

public record Board : IEnumerable<BoardSquare>
{
    public const int Height = 8;
    public const int Width = 8;
    public BoardSquare[][] Squares { get; init; }
    
    public Board(bool initialise = false)
    {
        if (initialise)
        {        
            Squares = new BoardSquare[Height][];
            InitialiseSquares();
        }
    }
    
    public bool TryGetSquare(int rowIdx, int colIdx, [MaybeNullWhen(false)] out BoardSquare square)
    {
        square = null;
        
        var isRowInBounds = rowIdx >= 0 && rowIdx < Height;
        var isColInBounds = colIdx >= 0 && colIdx < Width;

        if (!isRowInBounds || !isColInBounds)
        {
            return false;
        }
        
        square = Squares[rowIdx][colIdx];
        return true;
    }

    public bool TryGetUnoccupiedSquare(int rowIdx, int colIdx, [MaybeNullWhen(false)] out BoardSquare square)
    {
        return TryGetSquare(rowIdx, colIdx, out square)
               && !square.IsOccupied();
    }

    public BoardLocation? FindPiece(Piece piece)
    {
        var square = Squares.SelectMany(x => x)
            .FirstOrDefault(square => square.Piece == piece);
        
        return square is null
            ? null
            : new BoardLocation(square.RowIdx, square.ColIdx);
    }

    private void InitialiseSquares()
    {
        var colourType = ColourType.White;
        for (var i = 0; i < Height; i++)
        {
            Squares[i] = new BoardSquare[Width];
            
            for (var j = 0; j < Width; j++)
            {
                Squares[i][j] = new BoardSquare(colourType, i, j);
                colourType = colourType.ToOpposite();
            }

            colourType = colourType.ToOpposite();
        }
    }

    public IEnumerator<BoardSquare> GetEnumerator()
    {
        return Squares.SelectMany(x => x).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}