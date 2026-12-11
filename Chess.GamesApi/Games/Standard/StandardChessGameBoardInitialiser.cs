using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.GamesApi.Games.Standard;

public static class StandardChessGameBoardInitialiser
{
    public static void Initialise(Board board)
    {
        InitialiseBoardSide(board, ColourType.White);
        InitialiseBoardSide(board, ColourType.Black);
    }

    private static void InitialiseBoardSide(Board board, ColourType colour)
    {
        var baseRowIdx = colour is ColourType.White ? 0 : Board.Height - 1;
        var baseRow = board.Squares[baseRowIdx];
        
        InitialiseBaseRow(baseRow, colour);
        
        var secondRowIdx = colour is ColourType.White ? 1 : Board.Height - 2;
        var secondRow = board.Squares[secondRowIdx];
        
        InitialiseSecondRow(secondRow, colour);
    }

    private static void InitialiseBaseRow(BoardSquare[] squares, ColourType colour)
    {
        SetPiece(squares, 0, PieceType.Rook, colour, 1);
        SetPiece(squares, 1, PieceType.Knight, colour, 1);
        SetPiece(squares, 2, PieceType.Bishop, colour, 1);
        SetPiece(squares, 3, PieceType.Queen, colour);
        
        SetPiece(squares, Board.Width - 1, PieceType.Rook, colour, 2);
        SetPiece(squares, Board.Width - 2, PieceType.Knight, colour, 2);
        SetPiece(squares, Board.Width - 3, PieceType.Bishop, colour, 2);
        SetPiece(squares, Board.Width - 4, PieceType.King, colour);
    }
    
    private static void InitialiseSecondRow(BoardSquare[] squares, ColourType colour)
    {
        for (var i = 0; i < squares.Length; i++)
        {
            squares[i] = squares[i] with { Piece = new Piece(PieceType.Pawn, colour, i) };
        }
    }

    private static void SetPiece(BoardSquare[] squares, int idx, PieceType pieceType, ColourType colour, int number = 0)
    {
        squares[idx] = squares[idx] with { Piece = new Piece(pieceType, colour, number) };
    }
}