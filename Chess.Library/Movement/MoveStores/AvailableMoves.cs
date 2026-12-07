using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;

namespace Chess.Library.Movement.MoveStores;

public class AvailableMoves : Dictionary<PieceBoardLocation, HashSet<BoardLocation>>
{
}