using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;

namespace Chess.Library.Evaluators;

public class CheckmateEvaluator
{
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly CheckEvaluator _checkEvaluator;
    
    public CheckmateEvaluator(CaptureMovesStore captureMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _captureMovesStore = captureMovesStore;
        _checkEvaluator = checkEvaluator;
    }
    
    public bool IsCheckmate(ColourType colour)
    {
        if (!_checkEvaluator.IsInCheck(colour))
        {
            return false;
        }
        
        return !_captureMovesStore.Get(colour).Any();
    }
}