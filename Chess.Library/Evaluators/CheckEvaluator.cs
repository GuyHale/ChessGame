using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement.Stores;

namespace Chess.Library.Evaluators;

public class CheckEvaluator
{
    private readonly CaptureMovesStore _captureMovesStore;

    public CheckEvaluator(CaptureMovesStore captureMovesStore)
    {
        _captureMovesStore = captureMovesStore;
    }

    public bool IsInCheck(ColourType colour)
    {
        var kingPieceSquare = _captureMovesStore.Board.FindKingSquare(colour);
        var kingPieceLocation = new BoardLocation(kingPieceSquare.RowIdx, kingPieceSquare.ColIdx);
        
        var opponentCaptureMoves = _captureMovesStore.Get(colour.ToOpposite());
        
        return opponentCaptureMoves.Any(move => move.End == kingPieceLocation);
    }
}