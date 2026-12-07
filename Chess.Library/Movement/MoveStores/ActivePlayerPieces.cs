using System.Collections;
using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveStores;

public class ActivePlayerPieces : IEnumerable<KeyValuePair<Piece, BoardLocation>>
{
    public ActivePlayerPieces(Board initialisedBoard, ColourType colourType)
    {
        Board = initialisedBoard;
        ColourType = colourType;
    }
    
    public ColourType ColourType { get; init; }
    private Board Board { get; init; }

    private Dictionary<Piece, BoardLocation> PieceByBoardLocation
    {
        get
        {
            var pieces = new Dictionary<Piece, BoardLocation>();

            foreach (var square in Board)
            {
                if (square.Piece is not null
                    && square.Piece.IsColour(ColourType))
                {
                    pieces[square.Piece] = new BoardLocation(square.RowIdx, square.ColIdx);
                }
            }
            
            return pieces;
        }
    }

    public IEnumerator<KeyValuePair<Piece, BoardLocation>> GetEnumerator()
    {
        return PieceByBoardLocation.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}