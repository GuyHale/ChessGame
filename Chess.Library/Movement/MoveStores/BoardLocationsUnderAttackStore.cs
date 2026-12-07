using System.Diagnostics.CodeAnalysis;
using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Movement.MoveFinders;

namespace Chess.Library.Movement.MoveStores;

public record BoardLocationsUnderAttackStore
{
    private readonly Dictionary<ColourType, HashSet<BoardLocation>> _boardLocationsByColour = [];
    public Board Board { get; private set; }

    public BoardLocationsUnderAttackStore(Board board)
    {
        Board = board;
        
        Refresh(board);
    }

    public void Refresh(Board updatedBoard)
    {
        Board = updatedBoard;
        _boardLocationsByColour.Clear();

        RefreshBoardLocationsUnderAttackForColour(ColourType.White);
        RefreshBoardLocationsUnderAttackForColour(ColourType.Black);
    }

    public bool TryGetSquares(ColourType colour, [MaybeNullWhen(false)] out HashSet<BoardLocation> boardLocations)
    {
        return _boardLocationsByColour.TryGetValue(colour, out boardLocations);
    }

    private void RefreshBoardLocationsUnderAttackForColour(ColourType colour)
    {
        var activePieces = new ActivePlayerPieces(Board, colour);
        _boardLocationsByColour[colour] = new();
        
        foreach (var activePiece in activePieces)
        {
            var pieceBoardLocation = new PieceBoardLocation(activePiece.Key, activePiece.Value);
            
            var attackingThreat = pieceBoardLocation.Piece.PieceType switch
            {
                PieceType.Pawn => PawnMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Knight => KnightMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Bishop => BishopMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Rook => RookMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Queen => QueenMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.King => KingMovementFinder.Find(pieceBoardLocation, Board),
                _ => throw new NotImplementedException()
            };
            _boardLocationsByColour[colour].UnionWith(attackingThreat);
        }
    }
}