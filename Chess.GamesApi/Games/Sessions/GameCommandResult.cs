namespace Chess.GamesApi.Games.Sessions;

public enum GameCommandStatus
{
    Ok = 0,
    Invalid = 1,
    Conflict = 2,
}

public record GameCommandResult(GameCommandStatus Status, string? Error = null)
{
    public static GameCommandResult Ok { get; } = new(GameCommandStatus.Ok);

    public static GameCommandResult Invalid(string error) => new(GameCommandStatus.Invalid, error);

    public static GameCommandResult Conflict(string error) => new(GameCommandStatus.Conflict, error);
}
