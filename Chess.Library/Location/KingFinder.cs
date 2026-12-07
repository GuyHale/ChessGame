using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Location;

public static class KingFinder
{
    public static BoardLocation Find(Board board, ColourType colourType)
    {
        var kingSquare = board.Squares.SelectMany(x => x)
            .FirstOrDefault(square => square.Piece is not null
                                      && square.Piece.IsKing()
                                      && square.Piece.IsColour(colourType));

        if (kingSquare is null)
        {
            throw new Exception("Invalid King Square");
        }
        
        return new BoardLocation(kingSquare.RowIdx, kingSquare.ColIdx);
    }
}