using Chess.Library.Entities;

namespace Chess.Library.Pieces;

public static class PieceExtensions
{
    extension(Piece piece)
    {
        public bool IsKnight()
        {
            return piece.IsPieceType(PieceType.Knight);
        }

        public bool IsRook()
        {
            return piece.IsPieceType(PieceType.Rook);
        }

        public bool IsBishop()
        {
            return piece.IsPieceType(PieceType.Bishop);
        }

        public bool IsPawn()
        {
            return piece.IsPieceType(PieceType.Pawn);
        }

        public bool IsKing()
        {
            return piece.IsPieceType(PieceType.King);
        }

        public bool IsQueen()
        {
            return piece.IsPieceType(PieceType.Queen);
        }

        public bool IsColour(ColourType colourType) =>
            piece.IsColour(colourType);

        private bool IsPieceType(PieceType pieceType)
        {
            return piece.PieceType == pieceType;
        }
    }
}