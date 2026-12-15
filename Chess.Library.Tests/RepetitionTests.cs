using Chess.Library.Evaluators;
using Chess.Library.Positions;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

public class RepetitionTests
{
    [Fact]
    public void Start_position_key_matches_standard_fen()
    {
        var game = TestGame.Standard();

        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -", game.Key().Value);
    }

    [Fact]
    public void En_passant_square_is_only_in_the_key_when_a_capture_is_possible()
    {
        var game = TestGame.Standard();

        game.Play("e2", "e4");

        // No black pawn can take on e3, so the target does not distinguish the position.
        Assert.Equal("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq -", game.Key().Value);

        var withCapture = TestGame.FromFen("4k3/8/8/8/3p4/8/4P3/4K3 w - - 0 1");
        withCapture.Play("e2", "e4");
        Assert.EndsWith(" b - e3", withCapture.Key().Value);
    }

    [Fact]
    public void Knight_shuffle_repeats_the_start_position_three_times()
    {
        var game = TestGame.Standard();
        var evaluator = new DrawByRepetitionEvaluator();
        evaluator.ProcessPosition(game.Key());

        var cycle = new[] { "g1f3", "g8f6", "f3g1", "f6g8" };

        foreach (var move in cycle)
        {
            game.Play(move);
            evaluator.ProcessPosition(game.Key());
        }

        Assert.False(evaluator.Matches()); // start position seen twice

        foreach (var move in cycle)
        {
            game.Play(move);
            evaluator.ProcessPosition(game.Key());
        }

        Assert.True(evaluator.Matches()); // and now three times
    }

    [Fact]
    public void Lost_castling_rights_make_the_same_board_a_different_position()
    {
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var before = game.Key();

        game.Play("e1f1", "e8f8", "f1e1", "f8e8");

        Assert.NotEqual(before, game.Key());
        Assert.Equal("r3k2r/8/8/8/8/8/8/R3K2R w - -", game.Key().Value);
    }

    [Fact]
    public void Swapping_identical_pieces_gives_the_same_key()
    {
        // Piece numbers differ after the knights trade places, but the position is the same.
        var a = TestGame.FromFen("4k3/8/8/8/8/8/8/1N2K1N1 w - - 0 1");
        var b = TestGame.FromFen("4k3/8/8/8/8/8/8/1N2K1N1 w - - 0 1");
        b.Board.Squares[0][1].Piece = a.Board.Squares[0][6].Piece;
        b.Board.Squares[0][6].Piece = a.Board.Squares[0][1].Piece;

        Assert.Equal(a.Key(), b.Key());
    }

    [Fact]
    public void Equal_keys_hash_equally()
    {
        // Regression: the old Position record hashed by reference, so the dictionary never matched.
        var first = TestGame.Standard().Key();
        var second = TestGame.Standard().Key();

        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(2, new[] { first, second }.GroupBy(k => k).Single().Count());
    }
}
