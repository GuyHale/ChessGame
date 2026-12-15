using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;

namespace Chess.Library.Castling;

public class CastleMoveGenerator
{
    private readonly BoardStateMachine _boardStateMachine;
    private readonly Board _board;
    private readonly CastlingOptionsEvaluator  _castlingOptionsEvaluator;
    
    public CastleMoveGenerator(BoardStateMachine boardStateMachine,
        Board board,
        CastlingOptionsEvaluator castlingOptionsEvaluator)
    {
        _boardStateMachine = boardStateMachine;
        _board = board;
        _castlingOptionsEvaluator = castlingOptionsEvaluator;
    }

    public List<CastleMove> Generate(ColourType colourType)
    {
        var castleOptionTypeFlags = _castlingOptionsEvaluator.AvailableCastlingTypes(colourType);

        if (castleOptionTypeFlags is CastleOptionType.None)
        {
            return [];
        }
        
        List<CastleMove> castleMoves = [];
        
        foreach (var castleOptionType in Enum.GetValues<CastleOptionType>())
        {
            if (!castleOptionTypeFlags.HasFlag(castleOptionType))
            {
                continue;
            }
            
            var kingMove = KingMove(colourType, castleOptionType);
            var rookMove = RookMove(colourType, castleOptionType);
            castleMoves.Add(new CastleMove(kingMove, rookMove));
        }
        
        return castleMoves;
    }

    private Move KingMove(ColourType colourType, CastleOptionType castleType)
    {
        var kingSquare = _board.FindKingSquare(colourType);
        var preCastleLocation = new BoardLocation(kingSquare.RowIdx, kingSquare.ColIdx);

        var postCastleLocation = preCastleLocation with { ColIdx = CastledKingColumnIndex(castleType) };
        
        var kingCastleMove = new Move(postCastleLocation, preCastleLocation);
        return kingCastleMove;
    }
    
    private static Move RookMove(ColourType colourType, CastleOptionType castleType)
    {
        var rowIdx = colourType.IsWhite() ? 0 : Board.Height - 1;
        var colIdx = castleType.IsKingside() ? Board.Width - 1 : 0;
        
        var preCastleLocation = new BoardLocation(rowIdx, colIdx);
        
        var postCastleLocation = preCastleLocation with {ColIdx = CastledRookColumnIndex(castleType) };
        var rookCastleMove = new Move(postCastleLocation, preCastleLocation);
        return rookCastleMove;
    }

    private static int CastledKingColumnIndex(CastleOptionType castleOptionType) => castleOptionType switch
    {
        CastleOptionType.Kingside => Board.Width - 2,
        CastleOptionType.Queenside => 2,
        _ => throw new NotImplementedException(castleOptionType.ToString())
    };

    private static int CastledRookColumnIndex(CastleOptionType castleType) => castleType switch
    {
        CastleOptionType.Kingside => Board.Width - 3,
        CastleOptionType.Queenside => 3,
        _ => throw new NotImplementedException(castleType.ToString())
    };
}