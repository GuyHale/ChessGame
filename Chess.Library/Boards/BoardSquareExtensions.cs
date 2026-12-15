namespace Chess.Library.Boards;

public static class BoardSquareExtensions
{
    public static BoardSquare DeepClone(this BoardSquare boardSquare)
    {
        var square = new BoardSquare(
            boardSquare.ColourType,
            boardSquare.RowIdx,
            boardSquare.ColIdx);

        square.Piece = boardSquare.Piece is null ? null : boardSquare.Piece with { };
        return square;
    }
}