using Chess.GamesApi.Games;
using Chess.GamesApi.Games.Players;
using Chess.Library.Boards;
using Chess.Library.Movement;

namespace Chess.GamesApi.Tests;

// Plays a fixed list of moves given as from/to squares ("f2f3"), then waits until cancelled.
public class ScriptedPlayer : IPlayer
{
    private readonly Queue<string> _moves;

    public ScriptedPlayer(string name, params string[] moves)
    {
        Name = name;
        _moves = new Queue<string>(moves);
    }

    public string Name { get; }

    public int MovesRequested { get; private set; }

    public async Task<Move> ChooseMoveAsync(GameView view, CancellationToken ct)
    {
        MovesRequested++;

        if (!_moves.TryDequeue(out var move))
        {
            await Task.Delay(Timeout.Infinite, ct);
        }

        var start = Square(move![..2]);
        var end = Square(move[2..4]);

        // Unknown moves are returned as plain moves so tests can check the game ignores them.
        return view.LegalMoves.FirstOrDefault(m => m.Start == start && m.End == end, new Move(start, end));
    }

    private static BoardLocation Square(string name) => new(name[1] - '1', name[0] - 'a');
}
