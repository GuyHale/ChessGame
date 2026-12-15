using Chess.Library.Positions;

namespace Chess.Library.Evaluators;

public class DrawByRepetitionEvaluator
{
    private readonly Dictionary<Position, int> _positionsCounter = new();
    private int _maxRepetitions = 0;

    private const int Threshold = 3;
    
    public bool Matches()
    {
        return _maxRepetitions >= Threshold;
    }

    public void ProcessPosition(Position position)
    {
        if (!_positionsCounter.TryGetValue(position, out var positionCounter))
        {
            positionCounter = 1;
            _positionsCounter.Add(position, positionCounter);
        }
        else
        {
            _positionsCounter[position]++;
        }
        
        _maxRepetitions = Math.Max(_maxRepetitions, _positionsCounter[position]);
    }
}