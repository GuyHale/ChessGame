using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Games;
using Chess.Library.Movement.MoveStores;

namespace Chess.Library.Entities;

public record Turn(
    Player Player,
    Move Move,
    Board BeforeState,
    Board AfterState,
    AvailableMoves AvailableMoves, 
    Piece? CapturedPiece);