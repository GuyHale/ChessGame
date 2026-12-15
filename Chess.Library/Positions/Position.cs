using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Positions;

public record Position(BoardSnapshot Snapshot,
    ColourType Playing,
    HashSet<CastleMove> CastleMoves,
    HashSet<Move> EnPassantMoves)
{
    public virtual bool Equals(Position? other)
    {
        if (other is null)
        {
            return false;
        }
        
        return Snapshot.Equals(other.Snapshot)
            && Playing == other.Playing
            && SetsEqual(CastleMoves, other.CastleMoves)
            && SetsEqual(EnPassantMoves, other.EnPassantMoves);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Snapshot, Playing, CastleMoves, EnPassantMoves);
    }
    
    private static bool SetsEqual<T>(HashSet<T> set1, HashSet<T> set2)
    {
        return set1.Count == set2.Count
        && set1.All(set2.Contains);
    }
}