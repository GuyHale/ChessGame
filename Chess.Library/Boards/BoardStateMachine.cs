using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Helpers;
using Chess.Library.Movement;
using Chess.Library.Pieces;
using Chess.Library.Positions;

namespace Chess.Library.Boards;

/// <summary>
/// Applies and undoes moves. It does not check that a move is legal; that is the move generators' job.
/// Each move records every square it changed plus the previous <see cref="PositionState"/>, so undo is
/// exact for castling, en passant and promotion as well as normal moves.
/// </summary>
public class BoardStateMachine
{
    private readonly Board _board;
    private readonly Stack<UndoRecord> _history = [];

    public BoardStateMachine(Board board, PositionState? initialState = null)
    {
        _board = board;
        State = initialState ?? PositionState.Initial;
    }

    public PositionState State { get; private set; }

    public bool TryMove(Move move, out Piece? captured)
    {
        captured = null;

        if (!Board.IsInBounds(move.Start.RowIdx, move.Start.ColIdx)
            || !Board.IsInBounds(move.End.RowIdx, move.End.ColIdx)
            || Get(move.Start) is not { } mover)
        {
            return false;
        }

        var changes = new List<SquareChange>(4);

        switch (move.Kind)
        {
            case MoveKind.EnPassant:
                var capturedLocation = EnPassantCapturedLocation(move);
                captured = Get(capturedLocation);
                Set(capturedLocation, null, changes);
                break;

            case MoveKind.CastleKingside:
            case MoveKind.CastleQueenside:
                var side = CastlingSquares.Side(move.Kind);
                var rookStart = CastlingSquares.RookStart(mover.ColourType, side);
                var rookEnd = CastlingSquares.RookEnd(mover.ColourType, side);
                Set(rookEnd, Get(rookStart), changes);
                Set(rookStart, null, changes);
                break;

            default:
                captured = Get(move.End);
                break;
        }

        var landed = move.IsPromotion
            ? Promote(mover, move.PromoteTo ?? throw new InvalidOperationException($"Promotion move has no piece to promote to: {move}"))
            : mover;

        Set(move.End, landed, changes);
        Set(move.Start, null, changes);

        _history.Push(new UndoRecord(changes, State));
        State = NextState(State, move, mover, captured);

        return true;
    }

    public void Undo()
    {
        if (!_history.TryPop(out var record))
        {
            return;
        }

        // Restore in reverse order so a square changed twice ends up with its original piece.
        for (var i = record.Changes.Count - 1; i >= 0; i--)
        {
            var change = record.Changes[i];
            _board.Squares[change.Location.RowIdx][change.Location.ColIdx].Piece = change.Before;
        }

        State = record.StateBefore;
    }

    private static PositionState NextState(PositionState state,
        Move move,
        Piece mover,
        Piece? captured)
    {
        var rights = state.CastlingRights;

        if (mover.IsKing())
        {
            rights &= ~CastlingRightsExtensions.ForColour(mover.ColourType);
        }

        // Moving a rook off its corner, or capturing on a corner, removes that right.
        rights &= ~CastlingRightsExtensions.ForRookHomeSquare(move.Start);
        rights &= ~CastlingRightsExtensions.ForRookHomeSquare(move.End);

        var isPawnMoveOrCapture = mover.IsPawn() || captured is not null;
        var halfmoveClock = isPawnMoveOrCapture
            ? 0
            : state.HalfmoveClock + 1;

        BoardLocation? enPassantTarget = mover.IsPawn() && move.RowsMoved == 2
            ? new BoardLocation((move.Start.RowIdx + move.End.RowIdx) / 2, move.Start.ColIdx)
            : null;

        return new PositionState(mover.ColourType.ToOpposite(), rights, enPassantTarget, halfmoveClock);
    }

    // A fresh number keeps the promoted piece distinct from any piece of the same type already on the board.
    private Piece Promote(Piece pawn, PieceType pieceType)
    {
        var numbers = _board
            .Select(square => square.Piece)
            .WhereNotNull()
            .Where(piece => piece.PieceType == pieceType && piece.IsColour(pawn.ColourType))
            .Select(piece => piece.Number)
            .ToList();

        var number = numbers.Count == 0
            ? 0
            : numbers.Max() + 1;

        return new Piece(pieceType, pawn.ColourType, number);
    }

    // The captured pawn sits beside the capturing pawn's start square, on the destination's file.
    private static BoardLocation EnPassantCapturedLocation(Move move) => new(move.Start.RowIdx, move.End.ColIdx);

    private Piece? Get(BoardLocation location) => _board.GetPiece(location.RowIdx, location.ColIdx);

    private void Set(BoardLocation location, Piece? piece, List<SquareChange> changes)
    {
        changes.Add(new SquareChange(location, Get(location)));
        _board.Squares[location.RowIdx][location.ColIdx].Piece = piece;
    }

    private readonly record struct SquareChange(BoardLocation Location, Piece? Before);

    private sealed record UndoRecord(IReadOnlyList<SquareChange> Changes, PositionState StateBefore);
}
