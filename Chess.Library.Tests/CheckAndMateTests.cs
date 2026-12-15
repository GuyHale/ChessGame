using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

public class CheckAndMateTests
{
    [Fact]
    public void Black_king_attacked_by_rook_is_in_check()
    {
        // Regression: FindKingSquare ignored colour and returned the white king on a1.
        var game = TestGame.FromFen("4k3/8/8/8/4R3/8/8/K7 b - - 0 1");

        Assert.True(game.IsInCheck(ColourType.Black));
        Assert.False(game.IsInCheck(ColourType.White));
    }

    [Fact]
    public void Fools_mate_is_checkmate()
    {
        // Regression: checkmate looked for capture moves instead of legal moves.
        var game = TestGame.Standard();
        game.Play("f2f3", "e7e5", "g2g4", "d8h4");

        Assert.Empty(game.LegalMoves());
        Assert.True(game.Checkmate.IsCheckmate(ColourType.White));
        Assert.False(game.Stalemate.IsStalemate(ColourType.White));
    }

    [Fact]
    public void Back_rank_mate_is_checkmate()
    {
        var game = TestGame.FromFen("6k1/5ppp/8/8/8/8/8/R5K1 w - - 0 1");
        game.Play("a1", "a8");

        Assert.True(game.Checkmate.IsCheckmate(ColourType.Black));
    }

    [Fact]
    public void Check_with_an_escape_is_not_checkmate()
    {
        var game = TestGame.FromFen("4k3/8/8/8/4R3/8/8/K7 b - - 0 1");

        Assert.False(game.Checkmate.IsCheckmate(ColourType.Black));
        Assert.All(game.LegalMoves(), move => Assert.NotEqual(Fen.Square("e7"), move.End));
    }

    [Fact]
    public void A_pinned_piece_cannot_move_off_the_pin()
    {
        var game = TestGame.FromFen("4r1k1/8/8/8/8/8/4B3/4K3 w - - 0 1");

        Assert.DoesNotContain(game.LegalMoves(), move => move.Start == Fen.Square("e2"));
    }

    [Fact]
    public void Classic_stalemate_is_stalemate()
    {
        var game = TestGame.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

        Assert.True(game.Stalemate.IsStalemate(ColourType.Black));
        Assert.False(game.Checkmate.IsCheckmate(ColourType.Black));
    }

    [Fact]
    public void Stalemate_only_considers_the_side_to_move()
    {
        // White's king on a1 has no legal moves, but it is Black's turn and Black can move.
        var game = TestGame.FromFen("k7/8/8/8/8/8/2q5/K7 b - - 0 1");

        Assert.True(game.Stalemate.IsStalemate(ColourType.White));
        Assert.False(game.Stalemate.IsStalemate(game.SideToMove));
    }
}
