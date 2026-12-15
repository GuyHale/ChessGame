using Chess.GamesApi.Contracts;
using Chess.GamesApi.Entities;
using Chess.GamesApi.Games.Sessions;
using Chess.Library.Boards;
using Chess.Library.Entities;
using Microsoft.Extensions.Logging.Abstractions;

namespace Chess.GamesApi.Tests;

public class GameSessionTests
{
    private static GameSession StartManualGame()
    {
        var session = new GameSession(Guid.NewGuid(), GameMode.Manual, CancellationToken.None, NullLogger.Instance);
        _ = Task.Run(session.RunAsync);
        return session;
    }

    private static MoveRequest Move(string move)
        => new(new BoardLocation(move[1] - '1', move[0] - 'a'), new BoardLocation(move[3] - '1', move[2] - 'a'));

    private static async Task<List<GameEventDto>> AllEventsAsync(GameSession session)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        List<GameEventDto> events = [];

        await foreach (var gameEvent in session.SubscribeAsync(timeout.Token))
        {
            events.Add(gameEvent);
        }

        return events;
    }

    [Fact]
    public async Task A_submitted_move_is_applied_before_the_call_returns()
    {
        var session = StartManualGame();

        var result = await session.SubmitMoveAsync(Move("e2e4"), CancellationToken.None);

        Assert.Equal(GameCommandStatus.Ok, result.Status);
        Assert.Equal(1, session.GetState().Ply);
        Assert.Equal(ColourType.Black, session.GetState().SideToMove);
    }

    [Fact]
    public async Task An_illegal_move_is_rejected()
    {
        var session = StartManualGame();

        var result = await session.SubmitMoveAsync(Move("e2e5"), CancellationToken.None);

        Assert.Equal(GameCommandStatus.Invalid, result.Status);
        Assert.Equal(0, session.GetState().Ply);
    }

    [Fact]
    public async Task Fools_mate_streams_turns_then_the_outcome()
    {
        var session = StartManualGame();

        foreach (var move in new[] { "f2f3", "e7e5", "g2g4", "d8h4" })
        {
            Assert.Equal(GameCommandStatus.Ok, (await session.SubmitMoveAsync(Move(move), CancellationToken.None)).Status);
        }

        var events = await AllEventsAsync(session);

        GameEventType[] expected =
        [
            GameEventType.Started, GameEventType.Turn, GameEventType.Turn, GameEventType.Turn, GameEventType.Turn, GameEventType.Ended,
        ];
        Assert.Equal(expected, events.Select(e => e.Type));
        Assert.True(events[^2].Turn!.IsCheckmate);
        Assert.Equal(new GameOutcome(GameOutcomeType.BlackWin, GameEndReason.Checkmate), events[^1].Outcome);
        Assert.Equal(GameCommandStatus.Conflict, (await session.SubmitMoveAsync(Move("a2a3"), CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Resigning_ends_the_game()
    {
        var session = StartManualGame();

        var result = await session.ResignAsync(ColourType.White, CancellationToken.None);
        var events = await AllEventsAsync(session);

        Assert.Equal(GameCommandStatus.Ok, result.Status);
        Assert.Equal(new GameOutcome(GameOutcomeType.BlackWin, GameEndReason.Resignation), events[^1].Outcome);
        Assert.Equal(GameCommandStatus.Conflict, (await session.ResignAsync(ColourType.Black, CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Only_the_side_to_move_can_offer_a_draw_and_an_offer_lapses_after_a_move()
    {
        var session = StartManualGame();

        Assert.Equal(GameCommandStatus.Invalid, (await session.OfferDrawAsync(ColourType.Black, CancellationToken.None)).Status);
        Assert.Equal(GameCommandStatus.Ok, (await session.OfferDrawAsync(ColourType.White, CancellationToken.None)).Status);
        Assert.Equal(ColourType.White, session.GetState().DrawOfferedBy);
        Assert.Equal(GameCommandStatus.Conflict, (await session.OfferDrawAsync(ColourType.White, CancellationToken.None)).Status);

        await session.SubmitMoveAsync(Move("e2e4"), CancellationToken.None);

        Assert.Null(session.GetState().DrawOfferedBy);
        Assert.Equal(GameCommandStatus.Conflict, (await session.RespondToDrawOfferAsync(accept: true, CancellationToken.None)).Status);
    }

    [Fact]
    public async Task A_declined_offer_keeps_the_game_going_and_an_accepted_one_ends_it()
    {
        var session = StartManualGame();

        await session.OfferDrawAsync(ColourType.White, CancellationToken.None);
        Assert.Equal(GameCommandStatus.Ok, (await session.RespondToDrawOfferAsync(accept: false, CancellationToken.None)).Status);
        Assert.Null(session.GetState().Outcome);

        await session.OfferDrawAsync(ColourType.White, CancellationToken.None);
        Assert.Equal(GameCommandStatus.Ok, (await session.RespondToDrawOfferAsync(accept: true, CancellationToken.None)).Status);

        var events = await AllEventsAsync(session);
        Assert.Equal(new GameOutcome(GameOutcomeType.Draw, GameEndReason.Agreement), events[^1].Outcome);
    }

    [Fact]
    public async Task Random_games_start_by_themselves_and_refuse_submitted_moves()
    {
        var session = new GameSession(Guid.NewGuid(), GameMode.Random, CancellationToken.None, NullLogger.Instance);
        _ = Task.Run(session.RunAsync);

        Assert.Equal(GameCommandStatus.Conflict, (await session.SubmitMoveAsync(Move("e2e4"), CancellationToken.None)).Status);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        List<GameEventDto> events = [];
        await foreach (var gameEvent in session.SubscribeAsync(timeout.Token))
        {
            events.Add(gameEvent);
            if (events.Count == 3)
            {
                break;
            }
        }

        session.Stop();

        Assert.Equal(GameEventType.Started, events[0].Type);
        Assert.Equal(GameEventType.Turn, events[1].Type);
        Assert.Equal(GameEventType.Turn, events[2].Type);
    }
}
