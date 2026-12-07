using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Games;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Turns;

public static class TurnEngine
{
    public static Turn Execute(Player player, AvailableMoveStore availableMovesStore, Board board, Move move)
    {
        (Board newBoard, Piece? capturedPiece) = BoardMovementHandler.ApplyMove(board, move);
        
        return new Turn(player, move, board, newBoard, availableMovesStore.AvailableMoves(player.Colour), capturedPiece);
    }
}