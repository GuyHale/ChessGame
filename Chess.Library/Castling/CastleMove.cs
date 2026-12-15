using Chess.Library.Movement;

namespace Chess.Library.Castling;

public readonly record struct CastleMove(Move King, Move Rook);