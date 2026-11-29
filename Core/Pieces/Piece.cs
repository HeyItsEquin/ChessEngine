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
    
    public static PieceType? FromIndicator(string indicator) => indicator.ToLowerInvariant() switch
    {
        "p" => PieceType.Pawn,
        "n" => PieceType.Knight,
        "b" => PieceType.Bishop,
        "r" => PieceType.Rook,
        "q" => PieceType.Queen,
        "k" => PieceType.King,
        _ => null
    };

    public static PieceType? FromPromotionLetter(string s) => s switch
    {
        "q" => PieceType.Queen,
        "r" => PieceType.Rook,
        "b" => PieceType.Bishop,
        "n" => PieceType.Knight,
        _ => null
    };
}