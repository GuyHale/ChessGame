using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Turns;

public static class BoardMovementHandler
{
    public static (Board UpdatedBoard, Piece? CapturedPiece) ApplyMove(Board board, Move move)
    {
        var boardSquares = new BoardSquare[Board.Height][];
        Piece? capturedPiece = null;

        for (var i = 0; i <= Board.Height; i++)
        {
            boardSquares[i] = new BoardSquare[Board.Width];
            for (var j = 0; j <= Board.Width; j++)
            {
                var location = new BoardLocation(i, j);
                var square = boardSquares[i][j];
                
                var piece = move.PieceBoardLocation.Piece;
                
                if (SquareShouldChange(location, move, out var turnInvolvementType))
                {
                    piece = turnInvolvementType is TurnInvolvementType.MovedToSquare
                        ? move.PieceBoardLocation.Piece
                        : null;

                    if (turnInvolvementType is TurnInvolvementType.MovedToSquare
                        && square.IsOccupied())
                    {
                        capturedPiece = square.Piece;
                    }
                }
                
                var newSquare = square with { Piece = piece };
                boardSquares[i][j] = newSquare;
            }
        }
        
        var updatedBoard = new Board(){Squares = boardSquares};
        return (updatedBoard, capturedPiece);
    }

    private static bool SquareShouldChange(BoardLocation location, Move move, out TurnInvolvementType turnInvolementType)
    {
        turnInvolementType = TurnInvolvementType.NotInvolved;
        var shouldChange = false;

        if (location == move.PieceBoardLocation.Location)
        {
            turnInvolementType = TurnInvolvementType.MovedFromSquare;
            shouldChange = true;
        }
        else if (location == move.End)
        {
            turnInvolementType = TurnInvolvementType.MovedToSquare;
            shouldChange = true;
        }
        
        return shouldChange;
    }

    private enum TurnInvolvementType
    {
        NotInvolved = 0,
        MovedFromSquare = 1,
        MovedToSquare = 2
    }
}