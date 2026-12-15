using Chess.Library.Movement;

namespace Chess.GamesApi.Games.Players;

public class RandomPlayer : IPlayer
{
    private readonly TimeSpan _thinkingTime;

    public RandomPlayer(string name, TimeSpan thinkingTime)
    {
        Name = name;
        _thinkingTime = thinkingTime;
    }

    public string Name { get; }

    public async Task<Move> ChooseMoveAsync(GameView view, CancellationToken ct)
    {
        await Task.Delay(_thinkingTime, ct);

        return view.LegalMoves[Random.Shared.Next(view.LegalMoves.Count)];
    }
}
