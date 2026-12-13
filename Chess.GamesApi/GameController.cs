using System.Runtime.CompilerServices;
using Chess.GamesApi.Games.Standard;
using Chess.Library.Entities;
using Chess.Library.Turns;
using Microsoft.AspNetCore.Mvc;

namespace Chess.GamesApi;

[Route("api/[controller]")]
public class GameController : ControllerBase
{
    private readonly ILogger<GameController> _logger;

    public GameController(ILogger<GameController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public async IAsyncEnumerable<TurnSnapshot> StreamAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var game = new StandardChessGame();
        var turnsAsyncEnumerable = game.Play(ct);

        await foreach (var turn in turnsAsyncEnumerable)
        {
            yield return turn;
        }
    }
}