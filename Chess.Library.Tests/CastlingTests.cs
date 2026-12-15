using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;
using Chess.Library.Tests.Support;
using Chess.Library.Turns;

namespace Chess.Library.Tests;

public class CastlingTests
{
    private static List<MoveKind> CastleKinds(TestGame game)
        => game.LegalMoves().Where(m => m.IsCastle).Select(m => m.Kind).OrderBy(k => k).ToList();

    [Fact]
    public void Both_castles_are_offered_when_the_path_is_clear()
    {
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        var moves = game.LegalMoves();

        Assert.Contains(new Move(Fen.Square("e1"), Fen.Square("g1"), MoveKind.CastleKingside), moves);
        Assert.Contains(new Move(Fen.Square("e1"), Fen.Square("c1"), MoveKind.CastleQueenside), moves);
    }

    [Fact]
    public void Black_can_castle_too()
    {
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1");

        Assert.Equal(new List<MoveKind> { MoveKind.CastleKingside, MoveKind.CastleQueenside }, CastleKinds(game));
    }

    [Fact]
    public void Queenside_is_not_offered_with_a_piece_on_b1()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/RN2K2R w KQ - 0 1");

        Assert.Equal(new List<MoveKind> { MoveKind.CastleKingside }, CastleKinds(game));
    }

    [Fact]
    public void Cannot_castle_through_an_attacked_square()
    {
        // Black rook on f8 attacks f1.
        var game = TestGame.FromFen("4kr2/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.Equal(new List<MoveKind> { MoveKind.CastleQueenside }, CastleKinds(game));
    }

    [Fact]
    public void Cannot_castle_into_check()
    {
        // Black rook on g8 attacks g1.
        var game = TestGame.FromFen("6rk/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.Equal(new List<MoveKind> { MoveKind.CastleQueenside }, CastleKinds(game));
    }

    [Fact]
    public void Cannot_castle_out_of_check()
    {
        var game = TestGame.FromFen("4r1k1/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.Empty(CastleKinds(game));
    }

    [Fact]
    public void Queenside_is_allowed_when_only_b1_is_attacked()
    {
        // The rook passes b1 but the king does not, so an attack on b1 does not matter.
        var game = TestGame.FromFen("1r2k3/8/8/8/8/8/8/R3K3 w Q - 0 1");

        Assert.Equal(new List<MoveKind> { MoveKind.CastleQueenside }, CastleKinds(game));
    }

    [Fact]
    public void Pawn_attacks_on_the_kings_path_count()
    {
        // Black pawn on g2 attacks f1 even though it cannot move there.
        var game = TestGame.FromFen("4k3/8/8/8/8/8/6p1/4K2R w K - 0 1");

        Assert.Empty(CastleKinds(game));
    }

    [Fact]
    public void Castling_moves_king_and_rook_as_one_move_and_undo_restores_everything()
    {
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var keyBefore = game.Key();
        var stateBefore = game.State;

        var move = game.Play("e1", "g1");

        Assert.Equal(MoveKind.CastleKingside, move.Kind);
        Assert.Equal(PieceType.King, game.At("g1")?.PieceType);
        Assert.Equal(PieceType.Rook, game.At("f1")?.PieceType);
        Assert.Null(game.At("e1"));
        Assert.Null(game.At("h1"));
        Assert.Equal(CastlingRights.BlackKingside | CastlingRights.BlackQueenside, game.State.CastlingRights);
        Assert.Equal(ColourType.Black, game.SideToMove);

        game.Undo();

        Assert.Equal(keyBefore, game.Key());
        Assert.Equal(stateBefore, game.State);
    }

    [Fact]
    public void Queenside_castle_places_the_rook_on_d1()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/R3K3 w Q - 0 1");

        game.Play("e1", "c1");

        Assert.Equal(PieceType.King, game.At("c1")?.PieceType);
        Assert.Equal(PieceType.Rook, game.At("d1")?.PieceType);
        Assert.Null(game.At("a1"));
    }

    [Fact]
    public void A_castle_is_reported_as_a_single_king_turn()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/4K2R w K - 0 1");
        var castle = game.LegalMoves().Single(m => m.IsCastle);
        var engine = new TurnEngine(game.StateMachine);

        var snapshot = engine.Execute(new Player("White", ColourType.White), game.Board, castle);

        Assert.Equal(castle, snapshot.Turn.Move);
        Assert.Equal(PieceType.King, snapshot.Turn.MovedPiece.PieceType);
        Assert.Null(snapshot.Turn.CapturedPiece);
        Assert.Equal(PieceType.King, snapshot.Before.Value.GetPiece(0, 4)?.PieceType);
        Assert.Equal(PieceType.Rook, snapshot.After.Value.GetPiece(0, 5)?.PieceType);
    }

    [Fact]
    public void Moving_the_king_and_back_loses_both_rights()
    {
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        game.Play("e1f1", "e8f8", "f1e1", "f8e8");

        Assert.Equal(CastlingRights.None, game.State.CastlingRights);
        Assert.Empty(CastleKinds(game));
    }

    [Fact]
    public void Moving_a_rook_loses_only_that_side()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        game.Play("h1h2", "e8d8", "h2h1", "d8e8");

        Assert.Equal(CastlingRights.WhiteQueenside, game.State.CastlingRights);
        Assert.Equal(new List<MoveKind> { MoveKind.CastleQueenside }, CastleKinds(game));
    }

    [Fact]
    public void Capturing_a_rook_on_its_home_square_removes_that_right()
    {
        // Black bishop on g2 takes the rook on h1. A white rook later arriving on h1 must not restore the right.
        var game = TestGame.FromFen("4k3/8/8/8/8/8/6b1/R3K2R b KQ - 0 1");

        game.Play("g2", "h1");

        Assert.Equal(CastlingRights.WhiteQueenside, game.State.CastlingRights);
        Assert.DoesNotContain(MoveKind.CastleKingside, CastleKinds(game));
    }

    [Fact]
    public void Trial_moves_do_not_change_castling_rights()
    {
        // Generating legal moves tries every king and rook move and undoes it; rights must survive.
        var game = TestGame.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        for (var i = 0; i < 3; i++)
        {
            _ = game.LegalMoves();
        }

        Assert.Equal(CastlingRights.All, game.State.CastlingRights);
    }
}
