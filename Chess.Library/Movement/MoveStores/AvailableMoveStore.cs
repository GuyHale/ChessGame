using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Movement.MoveFinders;

namespace Chess.Library.Movement.MoveStores;

public record AvailableMoveStore
{
    private readonly AvailableMoves _availableMoves = [];
    private readonly BoardLocationsUnderAttackStore _boardLocationsUnderAttackStore;
    
    public Board Board { get; private set; }

    public AvailableMoveStore(Board board, BoardLocationsUnderAttackStore boardLocationsUnderAttackStore)
    {
        Board = board;
        _boardLocationsUnderAttackStore = boardLocationsUnderAttackStore;
        
        Refresh(board);
    }

    public void Refresh(Board updatedBoard)
    {
        Board = updatedBoard;
        _boardLocationsUnderAttackStore.Refresh(updatedBoard);
        _availableMoves.Clear();

        RefreshAvailableMovesForColour(ColourType.White);
        RefreshAvailableMovesForColour(ColourType.Black);
    }

    public AvailableMoves AvailableMoves(ColourType colour)
    {
        return (AvailableMoves)_availableMoves
            .Where(kvp => kvp.Key.Piece.IsColour(colour))
            .Where(kvp => kvp.Value.Any())
            .ToDictionary();
    }
    
    public AvailableMoves AvailablePieceMoves(ColourType colour, PieceType pieceType)
    {
        return (AvailableMoves)_availableMoves
            .Where(kvp => kvp.Key.Piece.IsColour(colour) && kvp.Key.Piece.PieceType == pieceType)
            .Where(kvp => kvp.Value.Any())
            .ToDictionary();
    }
    
    private void RefreshAvailableMovesForColour(ColourType colour)
    {
        var activePieces = new ActivePlayerPieces(Board, colour);
        if(!_boardLocationsUnderAttackStore.TryGetSquares(colour.ToOpposite(), out var oppositionAttackingThreat))
        {
            throw new InvalidDataException($"The colour {colour} is not a valid colour.");
        }
        
        foreach (var activePiece in activePieces)
        {
            var pieceBoardLocation = new PieceBoardLocation(activePiece.Key, activePiece.Value);
            
            var moves =  pieceBoardLocation.Piece.PieceType switch
            {
                PieceType.Pawn => PawnMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Knight => KnightMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Bishop => BishopMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Rook => RookMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.Queen => QueenMovementFinder.Find(pieceBoardLocation, Board),
                PieceType.King => KingMovementFinder.FindLocationsNotInCheck(pieceBoardLocation, oppositionAttackingThreat, Board),
                _ => throw new NotImplementedException()
            };

            _availableMoves[pieceBoardLocation] = moves;
        }
    }
}