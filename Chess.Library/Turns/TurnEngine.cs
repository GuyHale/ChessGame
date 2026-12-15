using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;

namespace Chess.Library.Turns;

public class TurnEngine
{
    private readonly BoardStateMachine _stateMachine;
    private PossibleMovesStore _possibleMovesStore;

    public TurnEngine(BoardStateMachine stateMachine, PossibleMovesStore possibleMovesStore)
    {
        _stateMachine = stateMachine;
        _possibleMovesStore = possibleMovesStore;
    }
    
    public TurnSnapshot Execute(Player player, Board board, Move move)
    {
        var piece = board.GetPiece(move.Start.RowIdx, move.Start.ColIdx);

        if (piece is null)
        {
            throw new InvalidOperationException($"Moving piece was not found {move}");
        }
        
        var beforeSnapshot = new BoardSnapshot(board);

        if (!_stateMachine.TryMove(move, out var captured))
        {
            throw new InvalidOperationException($"Move could not be completed by state machine: {move}");
        }
        
        _possibleMovesStore.Refresh();
        
        var afterSnapshot = new BoardSnapshot(board);

        var turn = new Turn(player,
            move,
            piece,
            captured);
        
        return new TurnSnapshot(turn, beforeSnapshot, afterSnapshot);
    }
}