using Chess.Library.Entities;
using Chess.Library.Entities.Boards;
using Chess.Library.Entities.Pieces;
using Chess.Library.Location;
using Chess.Library.Movement.MoveFinders;
using Chess.Library.Turns;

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
        return ToAvailableMoves(_availableMoves
            .Where(kvp => kvp.Key.Piece.IsColour(colour))
            .Where(kvp => kvp.Value.Any()));
    }
    
    public AvailableMoves AvailablePieceMoves(ColourType colour, PieceType pieceType)
    {
        return ToAvailableMoves(_availableMoves
            .Where(kvp => kvp.Key.Piece.IsColour(colour) && kvp.Key.Piece.PieceType == pieceType)
            .Where(kvp => kvp.Value.Any()));
    }

    // ToDictionary() returns a plain Dictionary, which can't be cast to the AvailableMoves subclass.
    private static AvailableMoves ToAvailableMoves(IEnumerable<KeyValuePair<PieceBoardLocation, HashSet<BoardLocation>>> moves)
    {
        var result = new AvailableMoves();
        foreach (var (pieceBoardLocation, locations) in moves)
        {
            result[pieceBoardLocation] = locations;
        }
        return result;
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

            moves.RemoveWhere(end => LeavesKingInCheck(pieceBoardLocation, end, colour));

            _availableMoves[pieceBoardLocation] = moves;
        }
    }

    // A move is only legal if the mover's own king isn't attacked once it has been played.
    private bool LeavesKingInCheck(PieceBoardLocation pieceBoardLocation, BoardLocation end, ColourType colour)
    {
        var (boardAfterMove, _) = BoardMovementHandler.ApplyMove(Board, new Move(pieceBoardLocation, end));
        var attacksAfterMove = new BoardLocationsUnderAttackStore(boardAfterMove);

        return attacksAfterMove.TryGetSquares(colour.ToOpposite(), out var attackedSquares)
               && attackedSquares.Contains(KingFinder.Find(boardAfterMove, colour));
    }
}