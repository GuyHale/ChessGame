using Chess.Library.Movement;

namespace Chess.GamesApi.Games.Players;

public interface IPlayer
{
    string Name { get; }

    Task<Move> ChooseMoveAsync(GameView view, CancellationToken ct);
}
