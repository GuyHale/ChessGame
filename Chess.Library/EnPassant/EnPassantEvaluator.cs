using Chess.Library.Boards;
using Chess.Library.Entities;
using Chess.Library.Movement;
using Chess.Library.Pieces;
using Chess.Library.Turns;

namespace Chess.Library.EnPassant;

public class EnPassantEvaluator
{
    private Move? _lastMove = null;
    private readonly Board _board;

    public EnPassantEvaluator(Board board)
    {
        _board = board;
    }

    public List<Move> CanEnPassant(ColourType colourType)
    {
        if (!_lastMove.HasValue)
        {
            return [];
        }
        
        var movedPiece = _board.GetPiece(_lastMove.Value.End.RowIdx, _lastMove.Value.End.ColIdx);
        
        if (movedPiece is null
            || !movedPiece.IsPawn()
            || !movedPiece.IsColour(colourType.ToOpposite()))
        {
            return [];
        }

        if (_lastMove.Value.RowsMoved != 2
            || _lastMove.Value.ColsMoved > 0)
        {
            return [];
        }

        List<Move> enPassantMoves = [];

        var squareBehindRowIdx = colourType.ToOpposite().IsWhite()
            ? _lastMove.Value.End.RowIdx - 1
            : _lastMove.Value.End.RowIdx + 1;

        var squareBehindLocation = _lastMove.Value.End with { RowIdx = squareBehindRowIdx };
        
        AppendEnPassantMoveIfValid(_lastMove.Value.End.RowIdx,
            _lastMove.Value.End.ColIdx + 1,
            squareBehindLocation,
            enPassantMoves);
        
        AppendEnPassantMoveIfValid(_lastMove.Value.End.RowIdx,
            _lastMove.Value.End.ColIdx - 1,
            squareBehindLocation,
            enPassantMoves);

        return enPassantMoves;
    }

    private void AppendEnPassantMoveIfValid(int enPassantRowIdx,
        int enPassantColIdx,
        BoardLocation squareBehindLocation,
        List<Move> enPassantMoves)
    {
        if (!CanEnPassant(enPassantRowIdx, enPassantColIdx))
        {
            return;
        }
        
        var startLocation = new BoardLocation(enPassantRowIdx, enPassantColIdx);
        var move = new Move(startLocation, squareBehindLocation);
        enPassantMoves.Add(move);
    }

    private bool CanEnPassant(int rowIdx, int colIdx)
    {
        if (!Board.IsInBounds(rowIdx, colIdx))
        {
            return false;
        }
        
        var piece = _board.GetPiece(rowIdx, colIdx);
        return piece is not null && piece.IsPawn();
    }
    
    public void ProcessTurnSnapshot(TurnSnapshot turnSnapshot)
    {
        _lastMove = turnSnapshot.Turn.Move;
    }
}