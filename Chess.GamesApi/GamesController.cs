using Chess.GamesApi.Contracts;
using Chess.GamesApi.Games.Sessions;
using Microsoft.AspNetCore.Mvc;

namespace Chess.GamesApi;

[ApiController]
[Route("api/games")]
public class GamesController : ControllerBase
{
    private readonly GameStore _gameStore;

    public GamesController(GameStore gameStore)
    {
        _gameStore = gameStore;
    }

    [HttpPost]
    public ActionResult<CreateGameResponse> Create(CreateGameRequest request)
    {
        var session = _gameStore.Create(request.Mode);

        return CreatedAtAction(nameof(GetState), new { id = session.Id }, new CreateGameResponse(session.Id));
    }

    [HttpGet("{id:guid}")]
    public ActionResult<GameStateDto> GetState(Guid id)
    {
        if (!_gameStore.TryGet(id, out var session))
        {
            return NotFound();
        }

        return session.GetState();
    }

    // Streams the game as a JSON array of events: everything so far, then live until the game ends.
    [HttpGet("{id:guid}/events")]
    public ActionResult<IAsyncEnumerable<GameEventDto>> Events(Guid id, CancellationToken ct)
    {
        if (!_gameStore.TryGet(id, out var session))
        {
            return NotFound();
        }

        return Ok(session.SubscribeAsync(ct));
    }

    [HttpPost("{id:guid}/moves")]
    public async Task<ActionResult<GameStateDto>> Move(Guid id, MoveRequest request, CancellationToken ct)
    {
        return await RunCommandAsync(id, session => session.SubmitMoveAsync(request, ct));
    }

    [HttpPost("{id:guid}/resign")]
    public async Task<ActionResult<GameStateDto>> Resign(Guid id, ColourRequest request, CancellationToken ct)
    {
        return await RunCommandAsync(id, session => session.ResignAsync(request.Colour, ct));
    }

    [HttpPost("{id:guid}/draw-offer")]
    public async Task<ActionResult<GameStateDto>> OfferDraw(Guid id, ColourRequest request, CancellationToken ct)
    {
        return await RunCommandAsync(id, session => session.OfferDrawAsync(request.Colour, ct));
    }

    [HttpPost("{id:guid}/draw-offer/accept")]
    public async Task<ActionResult<GameStateDto>> AcceptDraw(Guid id, CancellationToken ct)
    {
        return await RunCommandAsync(id, session => session.RespondToDrawOfferAsync(accept: true, ct));
    }

    [HttpPost("{id:guid}/draw-offer/decline")]
    public async Task<ActionResult<GameStateDto>> DeclineDraw(Guid id, CancellationToken ct)
    {
        return await RunCommandAsync(id, session => session.RespondToDrawOfferAsync(accept: false, ct));
    }

    private async Task<ActionResult<GameStateDto>> RunCommandAsync(Guid id, Func<GameSession, Task<GameCommandResult>> command)
    {
        if (!_gameStore.TryGet(id, out var session))
        {
            return NotFound();
        }

        var result = await command(session);

        return result.Status switch
        {
            GameCommandStatus.Ok => session.GetState(),
            GameCommandStatus.Conflict => Problem(result.Error, statusCode: StatusCodes.Status409Conflict),
            _ => Problem(result.Error, statusCode: StatusCodes.Status400BadRequest),
        };
    }
}
