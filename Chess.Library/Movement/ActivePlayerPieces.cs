using System.Collections;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Pieces;

namespace Chess.Library.Movement;

public class ActivePlayerPieces : IEnumerable<KeyValuePair<BoardLocation, Piece>>
{
    public ActivePlayerPieces(Board initialisedBoard, ColourType colourType)
    {
        Board = initialisedBoard;
        ColourType = colourType;
    }
    
    public ColourType ColourType { get; init; }
    private Board Board { get; init; }

    private Dictionary<BoardLocation, Piece> PieceByBoardLocation
    {
        get
        {
            var pieces = new Dictionary<BoardLocation, Piece>();

            foreach (var square in Board)
            {
                if (square.Piece is not null
                    && square.Piece.IsColour(ColourType))
                {
                    pieces[new BoardLocation(square.RowIdx, square.ColIdx)] = square.Piece;
                }
            }
            
            return pieces;
        }
    }

    public IEnumerator<KeyValuePair<BoardLocation, Piece>> GetEnumerator()
    {
        return PieceByBoardLocation.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}