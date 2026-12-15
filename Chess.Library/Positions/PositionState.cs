using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;

namespace Chess.Library.Positions;

/// <summary>
/// The parts of a position that are not visible on the board. Owned by <see cref="BoardStateMachine"/>,
/// updated by every move and restored by every undo, so trial moves cannot corrupt it.
/// </summary>
/// <param name="SideToMove">The colour whose turn it is.</param>
/// <param name="CastlingRights">Castles still permitted because the king and rook have not moved.</param>
/// <param name="EnPassantTarget">
/// The square a pawn skipped on its double step last move, if any. A pawn of
/// <paramref name="SideToMove"/> beside the moved pawn may capture onto it this move only.
/// </param>
/// <param name="HalfmoveClock">Moves by either side since the last pawn move or capture, for the 50-move rule.</param>
public readonly record struct PositionState(
    ColourType SideToMove,
    CastlingRights CastlingRights,
    BoardLocation? EnPassantTarget,
    int HalfmoveClock = 0)
{
    public static PositionState Initial { get; } = new(ColourType.White, CastlingRights.All, null);
}
