using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;

namespace Chess.Library.Castling;

/// <summary>
/// Produces each available castle as a single king move (e.g. e1 to g1) tagged with its
/// <see cref="MoveKind"/>. Applying it moves the rook as well.
/// </summary>
public class CastleMoveGenerator
{
    private readonly CastlingOptionsEvaluator _castlingOptionsEvaluator;

    public CastleMoveGenerator(CastlingOptionsEvaluator castlingOptionsEvaluator)
    {
        _castlingOptionsEvaluator = castlingOptionsEvaluator;
    }

    public List<Move> Generate(ColourType colour)
    {
        var available = _castlingOptionsEvaluator.AvailableCastlingTypes(colour);
        List<Move> moves = [];

        foreach (var side in new[] { CastleOptionType.Kingside, CastleOptionType.Queenside })
        {
            if ((available & side) != CastleOptionType.None)
            {
                moves.Add(new Move(
                    CastlingSquares.KingStart(colour),
                    CastlingSquares.KingEnd(colour, side),
                    CastlingSquares.Kind(side)));
            }
        }

        return moves;
    }
}
