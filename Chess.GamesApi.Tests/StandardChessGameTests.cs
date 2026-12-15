using Chess.GamesApi.Entities;
using Chess.GamesApi.Games;
using Chess.GamesApi.Games.Players;
using Chess.GamesApi.Games.Standard;
using Chess.Library.Entities;

namespace Chess.GamesApi.Tests;

public class StandardChessGameTests
{
    private static async Task<List<PlayedTurn>> PlayToEndAsync(StandardChessGame game)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        List<PlayedTurn> turns = [];

        await foreach (var turn in game.Play(timeout.Token))
        {
            turns.Add(turn);
        }

        return turns;
    }

    [Fact]
    public async Task Fools_mate_ends_in_checkmate_for_black()
    {
        var game = new StandardChessGame(new ScriptedPlayer("White", "f2f3", "g2g4"),
            new ScriptedPlayer("Black", "e7e5", "d8h4"));

        var turns = await PlayToEndAsync(game);

        Assert.Equal(4, turns.Count);
        Assert.True(turns[^1].IsCheckmate);
        Assert.Equal(new GameOutcome(GameOutcomeType.BlackWin, GameEndReason.Checkmate), game.Outcome);
        Assert.Empty(game.CurrentView.LegalMoves);
    }

    [Fact]
    public async Task An_illegal_move_is_ignored_and_the_player_asked_again()
    {
        var white = new ScriptedPlayer("White", "e2e5", "f2f3", "g2g4");
        var game = new StandardChessGame(white, new ScriptedPlayer("Black", "e7e5", "d8h4"));

        var turns = await PlayToEndAsync(game);

        Assert.Equal(4, turns.Count);
        Assert.Equal(3, white.MovesRequested);
        Assert.Equal(GameEndReason.Checkmate, game.Outcome?.Reason);
    }

    [Fact]
    public async Task Ending_the_game_cancels_the_move_being_awaited()
    {
        var white = new HumanPlayer("White");
        var game = new StandardChessGame(white, new HumanPlayer("Black"));
        var playing = PlayToEndAsync(game);

        Assert.True(game.TryEnd(new GameOutcome(GameOutcomeType.BlackWin, GameEndReason.Resignation)));

        var turns = await playing;
        Assert.Empty(turns);
        Assert.Equal(GameEndReason.Resignation, game.Outcome?.Reason);
        Assert.Equal(GameEndReason.Resignation, game.CurrentView.Outcome?.Reason);
        Assert.False(game.TryEnd(new GameOutcome(GameOutcomeType.Draw, GameEndReason.Agreement)));
    }

    [Fact]
    public void The_initial_view_has_twenty_legal_moves_for_white()
    {
        var game = new StandardChessGame(new HumanPlayer("White"), new HumanPlayer("Black"));

        Assert.Equal(0, game.CurrentView.Ply);
        Assert.Equal(ColourType.White, game.CurrentView.SideToMove);
        Assert.Equal(20, game.CurrentView.LegalMoves.Count);
        Assert.Null(game.CurrentView.Outcome);
    }
}
