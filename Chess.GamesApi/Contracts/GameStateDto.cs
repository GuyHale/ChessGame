using Chess.GamesApi.Entities;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;

namespace Chess.GamesApi.Contracts;

public record GameStateDto(Guid GameId,
    GameMode Mode,
    Player White,
    Player Black,
    int Ply,
    ColourType SideToMove,
    BoardSnapshot Board,
    IReadOnlyList<Move> LegalMoves,
    bool IsCheck,
    GameOutcome? Outcome,
    ColourType? DrawOfferedBy);
