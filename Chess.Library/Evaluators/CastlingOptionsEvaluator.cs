using Chess.Library.Boards;
using Chess.Library.Castling;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Movement.Stores;
using Chess.Library.Pieces;

namespace Chess.Library.Evaluators;

public class CastlingOptionsEvaluator
{
    private readonly CaptureMovesStore _captureMovesStore;
    private readonly Board _board;
    private readonly CheckEvaluator _checkEvaluator;

    private const int KingSquaresMoveCount = 2;
    
    private const int QueensideRookStartingColIdx = 0;
    private const int KingsideRookStartingColIdx = Board.Width - 1;

    private readonly List<Piece> _movedKings = [];
    private readonly List<Piece> _movedRooks = [];

    public CastlingOptionsEvaluator(Board board,
        CaptureMovesStore captureMovesStore,
        CheckEvaluator checkEvaluator)
    {
        _captureMovesStore = captureMovesStore;
        _board = board;
        _checkEvaluator = checkEvaluator;
    }

    public CastleOptionType AvailableCastlingTypes(ColourType colourType)
    {
        if (_checkEvaluator.IsInCheck(colourType))
        {
            return CastleOptionType.None;
        }
        
        var kingHasMoved = _movedKings.Any(piece => piece.IsColour(colourType));

        if (kingHasMoved)
        {
            return CastleOptionType.None;
        }
        
        var movedRooks = _movedRooks.Where(piece => piece.IsColour(colourType))
            .ToList();

        if (movedRooks.Count == 2)
        {
            return CastleOptionType.None;
        }
        
        var king = _board.FindKing(colourType); 
        
        var castlingType = CastleOptionType.None;
        
        var (kingsideRook, queensideRook) = UnmovedRooks(colourType);

        if (kingsideRook is null && queensideRook is null)
        {
            return CastleOptionType.None;
        }
        
        var moves = _captureMovesStore.Get(colourType.ToOpposite());

        if (kingsideRook is not null && CanCastleRookside(king, kingsideRook, moves))
        {
            castlingType |= CastleOptionType.Kingside;
        }
        if (queensideRook is not null && CanCastleRookside(king, queensideRook, moves))
        {
            castlingType |= CastleOptionType.Queenside;
        }
        
        return castlingType;
    }

    private (Piece? KingsideRook, Piece? QueensideRook) UnmovedRooks(ColourType colourType)
    {
        Piece? unmovedKingsideRook = null, unmovedQueensideRook = null;
        
        var rowIdx = colourType.IsWhite() ? 0 : Board.Height - 1;
        
        var kingsideRook = _board.GetPiece(rowIdx, KingsideRookStartingColIdx);

        if (kingsideRook is not null && !_movedRooks.Contains(kingsideRook))
        {
            unmovedKingsideRook = kingsideRook;
        }
        
        var queensideRook = _board.GetPiece(rowIdx, QueensideRookStartingColIdx);
        if (queensideRook is not null && !_movedRooks.Contains(queensideRook))
        {
            unmovedQueensideRook = queensideRook;
        }
        
        return (unmovedKingsideRook, unmovedQueensideRook);
    }

    private bool CanCastleRookside(Piece king, Piece rook, Moves opponentMoves)
    {
        var kingLocation = _board.GetPieceLocation(king);
        var rookLocation = _board.GetPieceLocation(rook);

        int colIdxIncrement = rookLocation.ColIdx > kingLocation.ColIdx
            ? 1
            : -1;

        int kingMoveCount = 0;

        while (kingMoveCount < KingSquaresMoveCount)
        {
            var newKingLocation = kingLocation with { ColIdx = kingLocation.ColIdx + colIdxIncrement};

            if (_board.IsOccupied(newKingLocation.RowIdx, newKingLocation.ColIdx))
            {
                return false;
            }

            var newKingLocationIsInCheck = opponentMoves.Any(x => x.End == newKingLocation);
            
            if(newKingLocationIsInCheck)
            {
                return false;
            }
            
            kingLocation = newKingLocation;
            kingMoveCount++;
        }
        
        return true;
    }

    public void ProcessMove(Move move)
    {
        var piece = _board.GetPiece(move.End.RowIdx, move.End.ColIdx);
        if (piece is null)
        {
            throw new InvalidOperationException("Piece is not found");
        }
        if (piece.IsKing())
        {
            _movedKings.Add(piece);
        }
        else if (piece.IsRook())
        {
            _movedRooks.Add(piece);
        }
    }
}