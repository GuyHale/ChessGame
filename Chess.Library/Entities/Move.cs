using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Entities;

public readonly record struct Move(PieceBoardLocation PieceBoardLocation, BoardLocation End);