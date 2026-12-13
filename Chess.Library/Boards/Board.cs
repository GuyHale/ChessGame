using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.Library.Boards;

public class Board : IEnumerable<BoardSquare>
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
        
        if (!IsInBounds(rowIdx, colIdx))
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

    public bool TryMovePiece(Move move, [MaybeNullWhen(false)] out Piece? captured)
    {
        captured = null;
        
        var start = move.Start;
        var end = move.End;
        
        if (!IsInBounds(start.RowIdx, start.ColIdx)
            || !IsInBounds(end.RowIdx, end.ColIdx)
            || !HasPiece(start.RowIdx, start.ColIdx, out var movingPiece))
        {
            return false;
        }
        
        captured = Squares[end.RowIdx][end.ColIdx].Piece;
        
        Squares[end.RowIdx][end.ColIdx].Piece = movingPiece;
        Squares[start.RowIdx][start.ColIdx].Piece = null;
        return true;
    }
    
    public Piece? GetPiece(int rowIdx, int colIdx) => Squares[rowIdx][colIdx].Piece;

    private bool HasPiece(int row, int col, [MaybeNullWhen(false)] out Piece? piece)
    {
        piece = null;
        var hasPiece = Squares[row][col].IsOccupied();

        if (hasPiece)
        {
            piece = Squares[row][col].Piece;
        }
        
        return hasPiece;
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
    
    private static bool IsInBounds(int rowIdx, int colIdx)
    {
        var isRowInBounds = rowIdx >= 0 && rowIdx < Height;
        var isColInBounds = colIdx >= 0 && colIdx < Width;
        return isRowInBounds && isColInBounds;
    }
}