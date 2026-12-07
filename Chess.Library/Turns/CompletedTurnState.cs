using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Turns;

public record CompletedTurnState(Board Board, AvailableMoves AvailableMoves, Turn Turn);