using System.Threading.Channels;
using Chess.Library.Movement;

namespace Chess.GamesApi.Games.Players;

// Waits for a move submitted from outside the game loop, e.g. by the API.
public class HumanPlayer : IPlayer
{
    private readonly Channel<Move> _moves = Channel.CreateUnbounded<Move>(new UnboundedChannelOptions
    {
        SingleReader = true,
    });

    public HumanPlayer(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public async Task<Move> ChooseMoveAsync(GameView view, CancellationToken ct)
    {
        return await _moves.Reader.ReadAsync(ct);
    }

    public bool TrySubmit(Move move) => _moves.Writer.TryWrite(move);
}
