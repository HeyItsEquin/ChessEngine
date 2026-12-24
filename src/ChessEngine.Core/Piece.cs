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
    
    public static Piece None => Decode(0);
    
    public static implicit operator int(Piece p) => Encode(p);

    internal static int Encode(Piece p)
        => (int)p.Type * (p.Color == PieceColor.White ? 1 : -1);

    internal static Piece Decode(int pr)
    {
        var clr = (pr < 0) ? PieceColor.Black : PieceColor.White;
        return new((PieceType)Math.Abs(pr), clr);
    }
    
    internal static PieceType TypeOf(int pr) => (PieceType)Math.Abs(pr);

    internal static int PawnOf(PieceColor clr)
        => Encode(new(PieceType.Pawn,clr));
    internal static int KnightOf(PieceColor clr)
        => Encode(new(PieceType.Knight,clr));
    internal static int BishopOf(PieceColor clr)
        => Encode(new(PieceType.Bishop,clr));
    internal static int RookOf(PieceColor clr)
        => Encode(new(PieceType.Rook,clr));
    internal static int QueenOf(PieceColor clr)
        => Encode(new(PieceType.Queen,clr));
    internal static int KingOf(PieceColor clr)
        => Encode(new(PieceType.King,clr));
}