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
    
    public static Piece? FromIndicator(string indicator) => indicator switch
    {
        "P" => new Pawn(PieceColor.White),
        "N" => new Knight(PieceColor.White),
        "B" => new Bishop(PieceColor.White),
        "R" => new Rook(PieceColor.White),
        "Q" => new Queen(PieceColor.White),
        "K" => new King(PieceColor.White),

        "p" => new Pawn(PieceColor.Black),
        "n" => new Knight(PieceColor.Black),
        "b" => new Bishop(PieceColor.Black),
        "r" => new Rook(PieceColor.Black),
        "q" => new Queen(PieceColor.Black),
        "k" => new King(PieceColor.Black),
        _ => null
    };

    public static PieceType? TypeFromIndicator(string indicator)
        => FromIndicator(indicator)?.Type;

    public static PieceType? TypeFromPromotionLetter(string s) => s switch
    {
        "q" => PieceType.Queen,
        "r" => PieceType.Rook,
        "b" => PieceType.Bishop,
        "n" => PieceType.Knight,
        _ => null
    };
}