using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.Library.Boards;

public class BoardStateMachine
{
    private Board _board { get; }
    private Stack<(Movement.Move Move, Piece? Captured)> _moves { get; } = [];

    public BoardStateMachine(Board board)
    {
        _board = board;
    }

    public bool TryMove(Move move, out Piece? captured)
    {
        var success = false;
        
        if (_board.TryMovePiece(move, out captured))
        {
            _moves.Push((move, captured));
            success = true;
        }
        
        return success;
    }

    public void Undo()
    {
        if (!_moves.TryPop(out var moveInfo))
        {
            return;
        }
        
        var reverseStart = moveInfo.Move.End;
        var reverseEnd = moveInfo.Move.Start;
        var reverseMove = new Move(reverseStart, reverseEnd);
        
        if (!_board.TryMovePiece(reverseMove, out var _))
        {
            throw new Exception($"Could not reverse move {reverseMove}");
        }

        _board.Squares[reverseStart.RowIdx][reverseStart.ColIdx].Piece = moveInfo.Captured;
    }
}