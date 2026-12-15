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
}