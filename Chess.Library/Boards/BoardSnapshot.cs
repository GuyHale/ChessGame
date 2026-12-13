namespace Chess.Library.Boards;

public record BoardSnapshot
{
    public Board Value { get; init; }

    public BoardSnapshot(Board board)
    {
        Value = new Board()
        {
            Squares = new BoardSquare[board.Squares.Length][]
        };

        for (var i = 0; i < board.Squares.Length; i++)
        {
            Value.Squares[i] = new BoardSquare[board.Squares[i].Length];

            for (var j = 0; j < board.Squares[i].Length; j++)
            {
                var square = board.Squares[i][j];
                
                Value.Squares[i][j] = new (square.ColourType, square.RowIdx, square.ColIdx);
                Value.Squares[i][j].Piece = square.Piece is null ? null : square.Piece with { };
            }
        }
    }
}