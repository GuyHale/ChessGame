using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;
using Chess.Library.Positions;

namespace Chess.Library.Boards;

/// <summary>
/// Applies and undoes moves. Each move records every square it changed plus the previous
/// <see cref="PositionState"/>, so undo is exact for castling and en passant as well as normal moves.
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
            || Get(move.Start) is not { } mover
            || !IsWellFormed(move, mover))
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

        Set(move.End, mover, changes);
        Set(move.Start, null, changes);

        _history.Push(new UndoRecord(changes, State));
        State = NextState(State, move, mover);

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

    private static PositionState NextState(PositionState state, Move move, Piece mover)
    {
        var rights = state.CastlingRights;

        if (mover.IsKing())
        {
            rights &= ~CastlingRightsExtensions.ForColour(mover.ColourType);
        }

        // Moving a rook off its corner, or capturing on a corner, removes that right.
        rights &= ~CastlingRightsExtensions.ForRookHomeSquare(move.Start);
        rights &= ~CastlingRightsExtensions.ForRookHomeSquare(move.End);

        BoardLocation? enPassantTarget = mover.IsPawn() && move.RowsMoved == 2
            ? new BoardLocation((move.Start.RowIdx + move.End.RowIdx) / 2, move.Start.ColIdx)
            : null;

        return new PositionState(mover.ColourType.ToOpposite(), rights, enPassantTarget);
    }

    private bool IsWellFormed(Move move, Piece mover)
    {
        switch (move.Kind)
        {
            case MoveKind.EnPassant:
                var captured = Get(EnPassantCapturedLocation(move));
                return mover.IsPawn()
                       && Get(move.End) is null
                       && captured is not null
                       && captured.IsPawn()
                       && !captured.IsColour(mover.ColourType);

            case MoveKind.CastleKingside:
            case MoveKind.CastleQueenside:
                var side = CastlingSquares.Side(move.Kind);
                var rook = Get(CastlingSquares.RookStart(mover.ColourType, side));
                return mover.IsKing()
                       && move.Start == CastlingSquares.KingStart(mover.ColourType)
                       && move.End == CastlingSquares.KingEnd(mover.ColourType, side)
                       && rook is not null
                       && rook.IsRook()
                       && rook.IsColour(mover.ColourType);

            default:
                return true;
        }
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
