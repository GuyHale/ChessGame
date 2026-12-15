using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;

namespace Chess.Library.Turns;

public record Turn(
    Player Player,
    Move Move,
    Piece MovedPiece,
    Piece? CapturedPiece);