using Chess.Library.Boards;

namespace Chess.Library.Movement;

public readonly record struct Move(BoardLocation Start, BoardLocation End);