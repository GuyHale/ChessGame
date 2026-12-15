using Chess.GamesApi.Entities;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Pieces;

namespace Chess.GamesApi.Contracts;

public record CreateGameRequest(GameMode Mode);

public record CreateGameResponse(Guid GameId);

public record MoveRequest(BoardLocation Start, BoardLocation End, PieceType? PromoteTo = null);

public record ColourRequest(ColourType Colour);
