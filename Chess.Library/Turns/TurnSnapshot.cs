using Chess.Library.Boards;

namespace Chess.Library.Turns;

public record TurnSnapshot(Turn Turn,
    BoardSnapshot Before,
    BoardSnapshot After);