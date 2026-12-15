using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Movement.Stores;
using Chess.Library.Pieces;

namespace Chess.Library.Evaluators;

/// <summary>
/// Decides which castles are available right now: the right must still be held, the king must
/// not be in check, every square between king and rook must be empty, and the king must not
/// pass through an attacked square. (Landing in check is ruled out by the legal-move filter.)
/// </summary>
public class CastlingOptionsEvaluator
{
    private readonly Board _board;
    private readonly BoardStateMachine _boardStateMachine;
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly CheckEvaluator _checkEvaluator;

    public CastlingOptionsEvaluator(Board board,
        BoardStateMachine boardStateMachine,
        CaptureMovesStore captureMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _board = board;
        _boardStateMachine = boardStateMachine;
        _captureMovesStore = captureMovesStore;
        _checkEvaluator = checkEvaluator;
    }

    public CastleOptionType AvailableCastlingTypes(ColourType colour)
    {
        var rights = _boardStateMachine.State.CastlingRights;
        var canKingside = rights.Has(colour, CastleOptionType.Kingside);
        var canQueenside = rights.Has(colour, CastleOptionType.Queenside);

        if ((!canKingside && !canQueenside) || _checkEvaluator.IsInCheck(colour))
        {
            return CastleOptionType.None;
        }

        var attackedSquares = _captureMovesStore.Get(colour.ToOpposite())
            .Select(move => move.End)
            .ToHashSet();

        var available = CastleOptionType.None;

        if (canKingside && CanCastle(colour, CastleOptionType.Kingside, attackedSquares))
        {
            available |= CastleOptionType.Kingside;
        }

        if (canQueenside && CanCastle(colour, CastleOptionType.Queenside, attackedSquares))
        {
            available |= CastleOptionType.Queenside;
        }

        return available;
    }

    private bool CanCastle(ColourType colour, CastleOptionType side, HashSet<BoardLocation> attackedSquares)
    {
        var kingStart = CastlingSquares.KingStart(colour);
        var kingEnd = CastlingSquares.KingEnd(colour, side);
        var rookStart = CastlingSquares.RookStart(colour, side);

        // Rights are only cleared by moves, so guard against boards set up without the pieces at home.
        var king = _board.GetPiece(kingStart.RowIdx, kingStart.ColIdx);
        var rook = _board.GetPiece(rookStart.RowIdx, rookStart.ColIdx);
        if (king is null || !king.IsKing() || !king.IsColour(colour)
            || rook is null || !rook.IsRook() || !rook.IsColour(colour))
        {
            return false;
        }

        // Every square strictly between king and rook must be empty (includes b1/b8 queenside).
        var step = Math.Sign(rookStart.ColIdx - kingStart.ColIdx);
        for (var col = kingStart.ColIdx + step; col != rookStart.ColIdx; col += step)
        {
            if (_board.IsOccupied(kingStart.RowIdx, col))
            {
                return false;
            }
        }

        // The king may not cross an attacked square. Its destination is checked here too;
        // the legal-move filter would also catch that.
        for (var col = kingStart.ColIdx + step; col != kingEnd.ColIdx + step; col += step)
        {
            if (attackedSquares.Contains(kingStart with { ColIdx = col }))
            {
                return false;
            }
        }

        return true;
    }
}
