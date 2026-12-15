using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Pieces;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

public class PromotionTests
{
    private static readonly PieceType[] PromotionPieces = [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private static List<Move> MovesFrom(TestGame game, string square)
        => game.LegalMoves().Where(m => m.Start == Fen.Square(square)).ToList();

    [Fact]
    public void A_pawn_reaching_the_last_rank_has_one_move_per_promotion_piece()
    {
        var game = TestGame.FromFen("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");

        var moves = MovesFrom(game, "a7");

        Assert.Equal(4, moves.Count);
        Assert.All(moves, move => Assert.Equal(MoveKind.Promotion, move.Kind));
        Assert.All(moves, move => Assert.Equal(Fen.Square("a8"), move.End));
        Assert.Equal(PromotionPieces.OrderBy(p => p), moves.Select(m => m.PromoteTo!.Value).OrderBy(p => p));
    }

    [Fact]
    public void Black_promotes_on_the_first_rank()
    {
        var game = TestGame.FromFen("4k3/8/8/8/8/8/p7/4K3 b - - 0 1");

        var moves = MovesFrom(game, "a2");

        Assert.Equal(4, moves.Count);
        Assert.All(moves, move => Assert.Equal(Fen.Square("a1"), move.End));
    }

    [Fact]
    public void Capturing_onto_the_last_rank_also_promotes()
    {
        // The pawn can push to a8 or take the rook on b8: four promotions each.
        var game = TestGame.FromFen("1r2k3/P7/8/8/8/8/8/4K3 w - - 0 1");

        var moves = MovesFrom(game, "a7");

        Assert.Equal(8, moves.Count);
        Assert.Equal(4, moves.Count(m => m.End == Fen.Square("b8")));
        Assert.All(moves, move => Assert.Equal(MoveKind.Promotion, move.Kind));
    }

    [Fact]
    public void Each_promotion_places_the_chosen_piece()
    {
        foreach (var pieceType in PromotionPieces)
        {
            var game = TestGame.FromFen("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");

            game.Play("a7", "a8", pieceType);

            Assert.Equal(pieceType, game.At("a8")?.PieceType);
            Assert.Equal(ColourType.White, game.At("a8")?.ColourType);
            Assert.Null(game.At("a7"));
        }
    }

    [Fact]
    public void Undo_restores_the_pawn_and_the_captured_piece()
    {
        var game = TestGame.FromFen("1r2k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        var keyBefore = game.Key();
        var stateBefore = game.State;
        var move = MovesFrom(game, "a7").Single(m => m.End == Fen.Square("b8") && m.PromoteTo == PieceType.Knight);

        Assert.True(game.StateMachine.TryMove(move, out var captured));
        Assert.Equal(PieceType.Rook, captured?.PieceType);
        Assert.Equal(PieceType.Knight, game.At("b8")?.PieceType);

        game.Undo();

        Assert.Equal(keyBefore, game.Key());
        Assert.Equal(stateBefore, game.State);
        Assert.Equal(PieceType.Pawn, game.At("a7")?.PieceType);
        Assert.Equal(ColourType.Black, game.At("b8")?.ColourType);
    }

    [Fact]
    public void A_promoted_piece_gets_a_number_unused_by_its_type()
    {
        var game = TestGame.FromFen("4k3/P7/8/8/8/8/8/Q3K3 w - - 0 1");
        var originalQueen = game.At("a1");

        game.Play("a7a8q");

        Assert.NotEqual(originalQueen, game.At("a8"));
    }

    [Fact]
    public void Equal_piece_records_on_different_squares_both_get_moves()
    {
        // Regression: active pieces were keyed by the Piece record, so one of two equal queens was dropped.
        var game = TestGame.FromFen("4k3/8/8/8/8/8/8/4K3 w - - 0 1");
        game.Board.Squares[0][0].Piece = new Piece(PieceType.Queen, ColourType.White, 0);
        game.Board.Squares[7][0].Piece = new Piece(PieceType.Queen, ColourType.White, 0);

        var moves = new PossibleMovesStore(game.Board).Get(ColourType.White);

        Assert.Contains(moves, m => m.Start == Fen.Square("a1"));
        Assert.Contains(moves, m => m.Start == Fen.Square("a8"));
    }

    [Fact]
    public void Promoting_can_deliver_checkmate()
    {
        var game = TestGame.FromFen("k7/7P/1K6/8/8/8/8/8 w - - 0 1");

        game.Play("h7h8q");

        Assert.True(game.Checkmate.IsCheckmate(ColourType.Black));
    }

    [Fact]
    public void A_pinned_pawn_cannot_promote()
    {
        // Promoting would expose the king on a7 to the rook on h7.
        var game = TestGame.FromFen("4k3/KP5r/8/8/8/8/8/8 w - - 0 1");

        Assert.Empty(MovesFrom(game, "b7"));
    }
}
