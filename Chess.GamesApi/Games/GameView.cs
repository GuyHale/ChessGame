using Chess.GamesApi.Entities;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.GamesApi.Games;

// An immutable picture of the game between moves. Legal move generation temporarily changes the live
// board, so callers outside the game loop read this instead of the board itself.
public record GameView(int Ply,
    ColourType SideToMove,
    BoardSnapshot Board,
    IReadOnlyList<Move> LegalMoves,
    bool IsCheck,
    GameOutcome? Outcome);
