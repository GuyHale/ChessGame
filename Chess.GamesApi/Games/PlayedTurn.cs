using Chess.Library.Turns;

namespace Chess.GamesApi.Games;

public record PlayedTurn(TurnSnapshot Snapshot, bool IsCheck, bool IsCheckmate);
