using Chess.Library.Entities;
using Chess.Library.Pieces;

namespace Chess.Library.Boards;

public class BoardSquare
{
    public BoardSquare(ColourType colour, int rowIdx, int colIdx)
    {
        ColourType = colour;
        RowIdx = rowIdx;
        ColIdx = colIdx;
    }
    
    public ColourType ColourType { get; init; }
    public Piece? Piece { get; set; }
    public int RowIdx { get; init; }
    public int ColIdx { get; init; }
    
    public bool IsOccupied() => Piece != null;
    
    public bool IsOccupiedByColour(ColourType colour)
        => Piece != null && Piece.ColourType == colour;

    public override bool Equals(object? obj)
    {
        if (obj is not BoardSquare other)
        {
            return false;
        }
        
        return ColourType == other.ColourType 
               && RowIdx == other.RowIdx 
               && ColIdx == other.ColIdx
               && Piece == other.Piece;
    }

    protected bool Equals(BoardSquare other)
    {
        return ColourType == other.ColourType 
               && Equals(Piece, other.Piece) 
               && RowIdx == other.RowIdx 
               && ColIdx == other.ColIdx;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine((int)ColourType, Piece, RowIdx, ColIdx);
    }
}