using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Chess.Library.Entities;
using Chess.Library.Helpers;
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

    public bool IsOccupied(int rowIdx, int colIdx) => Squares[rowIdx][colIdx].IsOccupied();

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

    public List<Piece> FindPieces(PieceType pieceType)
    {
        var pieces = Squares.SelectMany(x => x.Select(y => y.Piece));
        return pieces
            .Where(x => x is not null && x.PieceType == pieceType)
            .WhereNotNull()
            .ToList();
    }
    
    public Piece FindKing(ColourType colourType)
    {
        var king = FindKingSquare(colourType).Piece;

        if (king is null)
        {
            throw new InvalidOperationException("King was not found");
        }
        
        return king;
    }
    
    public BoardSquare FindKingSquare(ColourType colourType)
    {
        var squares = Squares.SelectMany(x => x);
        var kingLocation = squares.FirstOrDefault(x => x.Piece is not null
                                                       && x.Piece.IsKing()
                                                       && x.Piece.IsColour(colourType));

        if (kingLocation is null)
        {
            throw new InvalidOperationException("King was not found");
        }
        
        return kingLocation;
    }

    public BoardLocation GetPieceLocation(Piece piece)
    {
        var boardSquare = Squares
            .SelectMany(x => x)
            .FirstOrDefault(x => x.Piece == piece);

        if (boardSquare is null)
        {
            throw new InvalidOperationException("Piece was not found");
        }
        
        return new BoardLocation(boardSquare.RowIdx, boardSquare.ColIdx);
    }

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
    
    public static bool IsInBounds(int rowIdx, int colIdx)
    {
        var isRowInBounds = rowIdx >= 0 && rowIdx < Height;
        var isColInBounds = colIdx >= 0 && colIdx < Width;
        return isRowInBounds && isColInBounds;
    }
}