namespace ChessEngine.Core.Pieces;

public enum PieceColor { White, Black }
public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }

public abstract class Piece
{
    public abstract string Indicator { get; }
    public string FenIndicator => Color == PieceColor.White ? Indicator : Indicator.ToLowerInvariant();
    public abstract PieceType Type { get; }
    public PieceColor Color { get; }
    
    public Piece(PieceColor c) => Color = c;
}