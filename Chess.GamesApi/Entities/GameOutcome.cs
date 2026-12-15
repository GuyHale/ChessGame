namespace Chess.GamesApi.Entities;

public record GameOutcome(GameOutcomeType Result, GameEndReason Reason);
