using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Pieces;
using Chess.Library.Positions;
using Chess.Library.Promotion;
using Chess.Library.Tests.Support;

namespace Chess.Library.Tests;

/// <summary>
/// Plays many seeded random games and checks invariants on every move, using checks that do not
/// share caches with the code under test.
/// </summary>
public class RandomGameTests
{
    private const int Games = 40;
    private const int MaxPlies = 300;

    [Fact]
    public void Random_games_never_make_an_illegal_move_and_end_consistently()
    {
        var totals = new Dictionary<MoveKind, int>();
        var outcomes = new Dictionary<string, int>();

        for (var seed = 1; seed <= Games; seed++)
        {
            var outcome = PlayOneGame(new Random(seed), totals);
            outcomes[outcome] = outcomes.GetValueOrDefault(outcome) + 1;
        }

        // Castles come up often enough under the biased player to confirm they are exercised.
        // En passant and checkmate are rare in random play, so the fixed-position tests cover them.
        Assert.True(totals.GetValueOrDefault(MoveKind.CastleKingside) + totals.GetValueOrDefault(MoveKind.CastleQueenside) > 0,
            "No castles were played");
        Assert.True(outcomes.Keys.Any(o => o != "move limit"), "No game reached a result");
    }

    private static string PlayOneGame(Random random, Dictionary<MoveKind, int> totals)
    {
        var game = TestGame.Standard();
        var repetition = new DrawByRepetitionEvaluator();
        var fiftyMoveRule = new FiftyMoveRuleEvaluator(game.StateMachine);
        repetition.ProcessPosition(game.Key());

        for (var ply = 0; ply < MaxPlies; ply++)
        {
            var mover = game.SideToMove;
            var before = RawKey(game);
            var stateBefore = game.State;

            var moves = game.LegalMoves();

            // Trying and undoing every candidate must leave the position exactly as it was.
            Assert.Equal(before, RawKey(game));
            Assert.Equal(stateBefore, game.State);

            if (moves.Count == 0)
            {
                var inCheck = game.IsInCheck(mover);
                Assert.Equal(inCheck, game.Checkmate.IsCheckmate(mover));
                Assert.Equal(!inCheck, game.Stalemate.IsStalemate(mover));
                return inCheck ? "checkmate" : "stalemate";
            }

            var move = ChooseMove(game, moves, random);
            Assert.True(game.StateMachine.TryMove(move, out _));
            game.Possible.Refresh();
            game.Captures.Refresh();
            totals[move.Kind] = totals.GetValueOrDefault(move.Kind) + 1;

            Assert.False(KingIsAttacked(game, mover), $"{mover} left its king in check with {move}");
            Assert.Equal(mover.ToOpposite(), game.SideToMove);
            Assert.Equal(1, CountKings(game, ColourType.White));
            Assert.Equal(1, CountKings(game, ColourType.Black));
            Assert.False(PawnOnLastRank(game), $"A pawn was left on its last rank after {move}");

            repetition.ProcessPosition(game.Key(), game.State.HalfmoveClock == 0);

            if (repetition.Matches())
            {
                return "repetition";
            }

            if (InsufficientMaterialEvaluator.IsDraw(game.Board))
            {
                return "insufficient material";
            }

            if (fiftyMoveRule.IsDraw())
            {
                return "fifty-move rule";
            }
        }

        return "move limit";
    }

    // Random, but biased towards castles, en passant and captures so special moves are exercised
    // and games tend to finish before the move limit.
    private static Move ChooseMove(TestGame game, List<Move> moves, Random random)
    {
        var special = moves.Where(m => m.Kind is not MoveKind.Normal).ToList();
        if (special.Count > 0 && random.Next(2) == 0)
        {
            return special[random.Next(special.Count)];
        }

        var captures = moves.Where(m => game.Board.GetPiece(m.End.RowIdx, m.End.ColIdx) is not null).ToList();
        if (captures.Count > 0 && random.Next(2) == 0)
        {
            return captures[random.Next(captures.Count)];
        }

        return moves[random.Next(moves.Count)];
    }

    // Independent check: a fresh attack store built from the board alone.
    private static bool KingIsAttacked(TestGame game, ColourType colour)
    {
        var king = game.Board.FindKingSquare(colour);
        var attacks = new CaptureMovesStore(game.Board).Get(colour.ToOpposite());
        return attacks.Any(m => m.End.RowIdx == king.RowIdx && m.End.ColIdx == king.ColIdx);
    }

    private static bool PawnOnLastRank(TestGame game)
        => game.Board.Any(square => square.Piece is { } piece
                                    && piece.IsPawn()
                                    && PawnPromotion.IsPromotionSquare(new BoardLocation(square.RowIdx, square.ColIdx), piece.ColourType));

    private static int CountKings(TestGame game, ColourType colour)
        => game.Board.Count(square => square.Piece is { } piece && piece.IsKing() && piece.IsColour(colour));

    // Includes the en passant target whether or not a capture is possible, to detect any change at all.
    private static PositionKey RawKey(TestGame game) => PositionKey.From(game.Board, game.State, enPassantCapturePossible: true);
}
