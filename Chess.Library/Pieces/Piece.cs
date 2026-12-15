using Chess.Library.Entities;

namespace Chess.Library.Pieces;

public record Piece
{
    public Piece(PieceType pieceType, ColourType colourType, int number = 0)
    {
        PieceType = pieceType;
        ColourType = colourType;
        Number = number;
    }
    
    public PieceType PieceType { get; init; }
    public ColourType ColourType { get; init; }
    public int Number { get; init; }
    
    public bool IsColour(ColourType colourType) => ColourType == colourType;
}