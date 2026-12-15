using Chess.Library.Boards;

namespace Chess.Library.Evaluators;

public class FiftyMoveRuleEvaluator
{
    // Fifty moves by each side, counted in half-moves.
    private const int HalfmoveThreshold = 100;

    private readonly BoardStateMachine _boardStateMachine;

    public FiftyMoveRuleEvaluator(BoardStateMachine boardStateMachine)
    {
        _boardStateMachine = boardStateMachine;
    }

    public bool IsDraw() => _boardStateMachine.State.HalfmoveClock >= HalfmoveThreshold;
}
