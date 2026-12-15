using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.Library.EnPassant;

/// <summary>
/// Produces en passant captures from the en passant target held in <see cref="BoardStateMachine.State"/>.
/// The target is set by a double pawn step and cleared by the next move, so captures are only
/// offered on the immediately following turn. The moves are pseudo-legal; the legal-move filter
/// removes any that expose the king (e.g. both pawns leaving a rank pinned by a rook).
/// </summary>
public class EnPassantEvaluator
{
    private readonly Board _board;
    private readonly BoardStateMachine _boardStateMachine;

    public EnPassantEvaluator(Board board, BoardStateMachine boardStateMachine)
    {
        _board = board;
        _boardStateMachine = boardStateMachine;
    }

    public List<Move> Generate(ColourType colour)
    {
        var state = _boardStateMachine.State;
        if (state.EnPassantTarget is not { } target || state.SideToMove != colour)
        {
            return [];
        }

        // A capturing pawn stands one row behind the target, from its own point of view.
        var capturingRowIdx = target.RowIdx + (colour.IsWhite() ? -1 : 1);

        List<Move> moves = [];
        foreach (var colIdx in new[] { target.ColIdx - 1, target.ColIdx + 1 })
        {
            if (!Board.IsInBounds(capturingRowIdx, colIdx))
            {
                continue;
            }

            var piece = _board.GetPiece(capturingRowIdx, colIdx);
            if (piece is not null && piece.IsPawn() && piece.IsColour(colour))
            {
                moves.Add(new Move(new BoardLocation(capturingRowIdx, colIdx), target, MoveKind.EnPassant));
            }
        }

        return moves;
    }
}
