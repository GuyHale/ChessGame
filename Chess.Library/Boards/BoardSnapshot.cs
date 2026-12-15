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
                Value.Squares[i][j] = square.DeepClone();
            }
        }
    }

    public virtual bool Equals(BoardSnapshot? other)
    {
        if (other is null)
        {
            return false;
        }

        for (var i = 0; i < Board.Height; i++)
        {
            for (var j = 0; j < Board.Width; j++)
            {
                var otherSquare = other.Value.Squares[i][j];
                var square = Value.Squares[i][j];

                if (!square.Equals(otherSquare))
                {
                    return false;
                }
            }
        }
        
        return true;
    }
    
    public override int GetHashCode() => Value.GetHashCode();
}