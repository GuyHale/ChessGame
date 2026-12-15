using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.Library.Turns;

public record CompletedTurnState(Board Board, Moves Moves, Turn Turn);