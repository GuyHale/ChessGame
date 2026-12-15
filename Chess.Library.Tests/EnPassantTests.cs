using Chess.Library.EnPassant;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

public class EnPassantTests
{
    private static List<Move> EnPassantMoves(TestGame game)
        => game.LegalMoves().Where(m => m.Kind is MoveKind.EnPassant).ToList();

    [Fact]
    public void Offered_immediately_after_a_double_step()
    {
        var game = TestGame.FromFen("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1");

        game.Play("d7", "d5");

        Assert.Equal(Fen.Square("d6"), game.State.EnPassantTarget);
        var move = Assert.Single(EnPassantMoves(game));
        Assert.Equal(new Move(Fen.Square("e5"), Fen.Square("d6"), MoveKind.EnPassant), move);
    }

    [Fact]
    public void Black_can_capture_en_passant_too()
    {
        var game = TestGame.FromFen("4k3/8/8/8/3p4/8/4P3/4K3 w - - 0 1");

        game.Play("e2", "e4");

        var move = Assert.Single(EnPassantMoves(game));
        Assert.Equal(new Move(Fen.Square("d4"), Fen.Square("e3"), MoveKind.EnPassant), move);
    }

    [Fact]
    public void Not_offered_after_two_single_steps()
    {
        var game = TestGame.FromFen("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1");

        game.Play("d7d6", "e1e2", "d6d5");

        Assert.Empty(EnPassantMoves(game));
    }

    [Fact]
    public void Expires_if_not_taken_at_once()
    {
        var game = TestGame.FromFen("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1");

        game.Play("d7d5", "e1e2", "e8e7");

        Assert.Null(game.State.EnPassantTarget);
        Assert.Empty(EnPassantMoves(game));
    }

    [Fact]
    public void Capture_removes_the_passed_pawn_and_undo_restores_it()
    {
        var game = TestGame.FromFen("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1");
        game.Play("d7", "d5");
        var keyBefore = game.Key();
        var stateBefore = game.State;
        var move = Assert.Single(EnPassantMoves(game));

        Assert.True(game.StateMachine.TryMove(move, out var captured));

        Assert.Equal(PieceType.Pawn, captured?.PieceType);
        Assert.Equal(ColourType.Black, captured?.ColourType);
        Assert.Equal(PieceType.Pawn, game.At("d6")?.PieceType);
        Assert.Null(game.At("d5"));
        Assert.Null(game.At("e5"));

        game.Undo();

        Assert.Equal(keyBefore, game.Key());
        Assert.Equal(stateBefore, game.State);
        Assert.Equal(ColourType.Black, game.At("d5")?.ColourType);
        Assert.Equal(ColourType.White, game.At("e5")?.ColourType);
    }

    [Fact]
    public void A_pawn_of_the_passed_pawns_own_colour_is_not_offered_the_capture()
    {
        // Regression: any adjacent pawn was accepted, including Black's own pawn on c5.
        var game = TestGame.FromFen("4k3/3p4/8/2p1P3/8/8/8/4K3 b - - 0 1");

        game.Play("d7", "d5");

        // Check the generator itself too: the state machine would also reject the bad move later.
        var generated = new EnPassantEvaluator(game.Board, game.StateMachine).Generate(ColourType.White);
        Assert.All(generated, move => Assert.Equal(Fen.Square("e5"), move.Start));
        Assert.All(EnPassantMoves(game), move => Assert.Equal(Fen.Square("e5"), move.Start));
    }

    [Fact]
    public void Not_allowed_when_it_would_expose_the_king_along_the_rank()
    {
        // After exd6 both pawns leave the fifth rank and the rook on h5 would check the king on a5.
        var game = TestGame.FromFen("4k3/3p4/8/K3P2r/8/8/8/8 b - - 0 1");

        game.Play("d7", "d5");

        Assert.Empty(EnPassantMoves(game));
        Assert.Contains(game.LegalMoves(), m => m.Start == Fen.Square("e5") && m.End == Fen.Square("e6"));
    }

    [Fact]
    public void Can_be_the_only_escape_from_check()
    {
        // d7-d5 checks the king on e4; capturing en passant is the only legal reply.
        var game = TestGame.FromFen(EnPassantOnlyEscapeFen);

        game.Play("d7", "d5");

        Assert.True(game.IsInCheck(ColourType.White));
        var move = Assert.Single(game.LegalMoves());
        Assert.Equal(MoveKind.EnPassant, move.Kind);
        Assert.False(game.Checkmate.IsCheckmate(ColourType.White));
    }

    // Rooks on d1, f8 and a3 cover every square around the king on e4; the d1 rook also guards d5.
    private const string EnPassantOnlyEscapeFen = "5r1k/3p4/8/4P3/4K3/r7/8/3r4 b - - 0 1";
}
