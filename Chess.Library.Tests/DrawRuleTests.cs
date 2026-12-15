using Chess.Library.Evaluators;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

public class DrawRuleTests
{
    [Fact]
    public void Halfmove_clock_counts_piece_moves_and_resets_on_pawn_moves_and_captures()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/p7/R3K3 w - - 7 1");

        game.Play("e1e2");
        Assert.Equal(8, game.State.HalfmoveClock);

        game.Play("e8e7");
        Assert.Equal(9, game.State.HalfmoveClock);

        game.Play("a1a2");
        Assert.Equal(0, game.State.HalfmoveClock);

        game.Undo();
        Assert.Equal(9, game.State.HalfmoveClock);
    }

    [Fact]
    public void A_pawn_move_resets_the_halfmove_clock()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/P7/4K3 w - - 40 1");

        game.Play("a2a3");

        Assert.Equal(0, game.State.HalfmoveClock);
    }

    [Fact]
    public void Fifty_moves_without_a_pawn_move_or_capture_is_a_draw()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/R3K3 w - - 99 1");
        var evaluator = new FiftyMoveRuleEvaluator(game.StateMachine);

        Assert.False(evaluator.IsDraw());

        game.Play("a1a2");

        Assert.True(evaluator.IsDraw());
    }

    [Fact]
    public void A_capture_on_the_last_move_avoids_the_fifty_move_draw()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/r7/R3K3 w - - 99 1");
        var evaluator = new FiftyMoveRuleEvaluator(game.StateMachine);

        game.Play("a1a2");

        Assert.False(evaluator.IsDraw());
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1")]          // king v king
    [InlineData("4k3/8/8/8/8/8/8/2B1K3 w - - 0 1")]        // king and bishop v king
    [InlineData("4k3/8/8/8/8/8/8/1N2K3 w - - 0 1")]        // king and knight v king
    [InlineData("4kb2/8/8/8/8/8/8/2B1K3 w - - 0 1")]       // bishops on the same square colour
    [InlineData("4k3/8/8/8/8/4B3/8/2B1K3 w - - 0 1")]      // two bishops, both on one square colour
    public void Dead_positions_are_insufficient_material(string fen)
    {
        var game = TestGame.FromFen(fen);

        Assert.True(InsufficientMaterialEvaluator.IsDraw(game.Board));
    }

    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/2B1KB2 w - - 0 1")]       // two bishops on opposite colours (regression)
    [InlineData("2b1k3/8/8/8/8/8/8/2B1K3 w - - 0 1")]      // bishops on opposite square colours
    [InlineData("4k3/8/8/8/8/8/8/1N2KN2 w - - 0 1")]       // two knights: a mate is still possible
    [InlineData("1n2k3/8/8/8/8/8/8/1N2K3 w - - 0 1")]      // knight v knight
    [InlineData("4k3/8/8/8/8/8/8/1NB1K3 w - - 0 1")]       // bishop and knight
    [InlineData("4k3/8/8/8/8/8/P7/4K3 w - - 0 1")]         // a pawn
    [InlineData("4k3/8/8/8/8/8/8/R3K3 w - - 0 1")]         // a rook
    public void Positions_where_mate_is_possible_are_not_insufficient_material(string fen)
    {
        var game = TestGame.FromFen(fen);

        Assert.False(InsufficientMaterialEvaluator.IsDraw(game.Board));
    }
}
