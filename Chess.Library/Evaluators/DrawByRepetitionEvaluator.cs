using Chess.Library.Positions;

namespace Chess.Library.Evaluators;

/// <summary>
/// Counts how often each position has occurred and reports a draw once any reaches three.
/// Call <see cref="ProcessPosition"/> with the starting position and after every move.
/// </summary>
public class DrawByRepetitionEvaluator
{
    private const int Threshold = 3;

    private readonly Dictionary<PositionKey, int> _positionCounts = new();
    private int _maxRepetitions;

    public bool Matches() => _maxRepetitions >= Threshold;

    /// <param name="position">The position after the move.</param>
    /// <param name="afterIrreversibleMove">
    /// True after a pawn move or a capture. No earlier position can recur after one,
    /// so the history is cleared to keep it small.
    /// </param>
    public void ProcessPosition(PositionKey position, bool afterIrreversibleMove = false)
    {
        if (afterIrreversibleMove)
        {
            _positionCounts.Clear();
        }

        var count = _positionCounts.GetValueOrDefault(position) + 1;
        _positionCounts[position] = count;

        _maxRepetitions = Math.Max(_maxRepetitions, count);
    }
}
