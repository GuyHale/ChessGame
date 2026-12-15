using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement.Finders;
using Chess.Library.Pieces;
using Chess.Library.Promotion;
using Chess.Library.Turns;

namespace Chess.Library.Movement.Stores;

public class PossibleMovesStore : IEndOfTurnAction
{
    private readonly Dictionary<ColourType, Moves> _movesByColour = [];
    public Board Board { get; private set; }

    public PossibleMovesStore(Board board)
    {
        Board = board;
        
        Refresh();
    }

    public void Refresh()
    {
        _movesByColour.Clear();

        RefreshColoursPossibleMoves(ColourType.White);
        RefreshColoursPossibleMoves(ColourType.Black);
    }

    public Moves Get(ColourType colour)
    {
        _ = _movesByColour.TryGetValue(colour, out var possibleMoves);
        return new Moves(possibleMoves ?? []);
    }

    private void RefreshColoursPossibleMoves(ColourType colour)
    {
        var activePieces = new ActivePlayerPieces(Board, colour);

        var moves = new Moves();
        _movesByColour[colour] = moves;
        
        foreach (var activePiece in activePieces)
        {
            var location = activePiece.Key;
            
            var possiblePieceMoves = activePiece.Value.PieceType switch
            {
                PieceType.Pawn => PawnMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                PieceType.Knight => KnightMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                PieceType.Bishop => BishopMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                PieceType.Rook => RookMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                PieceType.Queen => QueenMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                PieceType.King => KingMovementFinder.Find(location, activePiece.Value.ColourType, Board),
                _ => throw new NotImplementedException()
            };
            
            var possibleMoves = GetPossibleMoves(location, activePiece.Value, possiblePieceMoves);
            
            moves.UnionWith(possibleMoves);
        }
    }

    private HashSet<Move> GetPossibleMoves(BoardLocation start,
        Piece piece,
        HashSet<BoardLocation> possibleEndLocations)
    {
        HashSet<Move> moves = [];

        foreach (var end in possibleEndLocations)
        {
            // A pawn reaching its last rank must promote, so it gets one move per promotion piece.
            if (piece.IsPawn()
                && PawnPromotion.IsPromotionSquare(end, piece.ColourType))
            {
                moves.UnionWith(PawnPromotion.ToPromotionMoves(start, end));
                continue;
            }

            moves.Add(new Move(start, end));
        }
        
        return moves;
    }

    public void Act()
    {
        Refresh();
    }
}