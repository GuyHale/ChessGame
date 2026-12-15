namespace Chess.GamesApi.Entities;

public enum GameEndReason
{
    None = 0,
    Checkmate = 1,
    Resignation = 2,
    Stalemate = 3,
    Repetition = 4,
    FiftyMoveRule = 5,
    InsufficientMaterial = 6,
    Agreement = 7,
}
