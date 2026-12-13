using System.Collections;

namespace Chess.Library.Movement;

public class Moves : IEnumerable<Move>
{
    private readonly HashSet<Move> _moves;

    public Moves()
    {
        _moves = [];
    }

    public Moves(IEnumerable<Move> moves)
    {
        _moves = moves.ToHashSet();
    }

    public IEnumerator<Move> GetEnumerator()
    {
        return _moves.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
    
    public bool Add(Move move) => _moves.Add(move);
    public bool Remove(Move move) => _moves.Remove(move);
    
    public void UnionWith(IEnumerable<Move> moves)
    {
        _moves.UnionWith(moves);
    }
}