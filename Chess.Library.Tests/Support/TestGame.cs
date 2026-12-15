using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.EnPassant;
using Chess.Library.Entities;
using Chess.Library.Evaluators;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Pieces;
using Chess.Library.Positions;

namespace Chess.Library.Tests.Support;

/// <summary>
/// Wires the engine components together the same way StandardChessGame does, around a FEN position.
/// </summary>
public sealed class TestGame
{
    private TestGame(string fen)
    {
        var (board, state) = Fen.Parse(fen);
        Board = board;
        StateMachine = new BoardStateMachine(board, state);
        Possible = new PossibleMovesStore(board);
        Captures = new CaptureMovesStore(board);
        Check = new CheckEvaluator(Captures);
        var castlingOptions = new CastlingOptionsEvaluator(board, StateMachine, Captures, Check);
        Legal = new LegalMovesStore(StateMachine, Possible, Captures, Check,
            new CastleMoveGenerator(castlingOptions), new EnPassantEvaluator(board, StateMachine));
        Checkmate = new CheckmateEvaluator(Legal, Check);
        Stalemate = new StalemateEvaluator(Legal, Check);
    }

    public static TestGame FromFen(string fen) => new(fen);
    public static TestGame Standard() => new(Fen.Start);

    public Board Board { get; }
    public BoardStateMachine StateMachine { get; }
    public PossibleMovesStore Possible { get; }
    public CaptureMovesStore Captures { get; }
    public CheckEvaluator Check { get; }
    public LegalMovesStore Legal { get; }
    public CheckmateEvaluator Checkmate { get; }
    public StalemateEvaluator Stalemate { get; }

    public PositionState State => StateMachine.State;
    public ColourType SideToMove => State.SideToMove;

    public List<Move> LegalMoves() => Legal.Get(SideToMove).ToList();

    public bool IsInCheck(ColourType colour)
    {
        Captures.Refresh();
        return Check.IsInCheck(colour);
    }

    /// <summary>Plays the legal move from one square to another for the side to move.</summary>
    public Move Play(string from, string to)
    {
        var start = Fen.Square(from);
        var end = Fen.Square(to);
        var matches = LegalMoves().Where(m => m.Start == start && m.End == end).ToList();
        Assert.True(matches.Count == 1, $"Expected exactly one legal move {from}-{to} for {SideToMove}, found {matches.Count}");

        Assert.True(StateMachine.TryMove(matches[0], out _));
        Refresh();
        return matches[0];
    }

    public void Play(params string[] moves)
    {
        foreach (var move in moves)
        {
            Play(move[..2], move[2..4]);
        }
    }

    public void Undo()
    {
        StateMachine.Undo();
        Refresh();
    }

    public Piece? At(string square)
    {
        var location = Fen.Square(square);
        return Board.GetPiece(location.RowIdx, location.ColIdx);
    }

    public PositionKey Key()
    {
        var enPassantPossible = LegalMoves().Any(m => m.Kind is MoveKind.EnPassant);
        return PositionKey.From(Board, State, enPassantPossible);
    }

    private void Refresh()
    {
        Possible.Refresh();
        Captures.Refresh();
    }
}
