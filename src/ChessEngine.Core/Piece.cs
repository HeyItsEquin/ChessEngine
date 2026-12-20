namespace ChessEngine.Core;

public enum PieceColor { White, Black }
public enum PieceType { None, Pawn, Knight, Bishop, Rook, Queen, King }

public readonly record struct Piece(PieceType Type, PieceColor Color)
{
    public bool IsNone => Type == PieceType.None;
    
    public string FenIndicator => Type switch
    {
        PieceType.Pawn => Color == PieceColor.White ? "P" : "p",
        PieceType.Knight => Color == PieceColor.White ? "N" : "n",
        PieceType.Bishop => Color == PieceColor.White ? "B" : "b",
        PieceType.Rook => Color == PieceColor.White ? "R" : "r",
        PieceType.Queen => Color == PieceColor.White ? "Q" : "q",
        PieceType.King => Color == PieceColor.White ? "K" : "k",
        _ => "??"
    };
    
    public static Piece FromIndicator(string indicator) => indicator switch
    {
        "P" => new(PieceType.Pawn,PieceColor.White),
        "N" => new(PieceType.Knight,PieceColor.White),
        "B" => new(PieceType.Bishop,PieceColor.White),
        "R" => new(PieceType.Rook,PieceColor.White),
        "Q" => new(PieceType.Queen,PieceColor.White),
        "K" => new(PieceType.King,PieceColor.White),

        "p" => new(PieceType.Pawn,PieceColor.Black),
        "n" => new(PieceType.Knight,PieceColor.Black),
        "b" => new(PieceType.Bishop,PieceColor.Black),
        "r" => new(PieceType.Rook,PieceColor.Black),
        "q" => new(PieceType.Queen,PieceColor.Black),
        "k" => new(PieceType.King,PieceColor.Black),

        _ => new(PieceType.None,PieceColor.White)
    };

    public static PieceType TypeFromPromotionIndicator(string promo) => promo.ToLowerInvariant() switch
    {
        "q" => PieceType.Queen,
        "r" => PieceType.Rook,
        "b" => PieceType.Bishop,
        "n" => PieceType.Knight,
        _ => PieceType.None
    };
    
    public static Piece None => new(PieceType.None,PieceColor.White);
}