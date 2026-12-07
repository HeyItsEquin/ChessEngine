using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public class UCIParseException(string uci) : ArgumentException($"Failed to parse UCI: '{uci}' is not a valid UCI string");

public enum MoveError { None, IllegalMove, MissingPromotion, GameNotRunning }

public enum MoveType
{
    Normal,
    DoublePawnPush,
    EnPassant,
    CastleKingSide,
    CastleQueenSide,
    Promotion
}

public readonly record struct Move
{
    public Position From { get; init; }
    public Position To { get; init; }
    public Piece? Piece { get; init; }

    public Position? CaptureSquare { get; init; }
    public Piece? Captured { get; init; }

    public MoveType Type { get; init; }
    public PieceType? Promotion { get; init; }

    public bool IsCapture => Captured is not null;

    public override string ToString() => $"{Piece?.FenIndicator}{From}{To}";

    public string UCI() => $"{From}{To}{(Promotion is PieceType p ? PromotionLetter(p) : "")}";
    
    public static Move FromUCI(string uci)
    {
        if (uci.Length < 4 || uci.Length > 5)
            throw new UCIParseException(uci);

        var fromStr = uci[..2];
        var toStr = uci[2..];
        string? promotionStr = null;

        if (uci.Length == 5)
        {
            promotionStr = toStr[2].ToString();
            toStr = toStr[..2];
        }
        
        var from = Position.FromUCI(fromStr);
        var to = Position.FromUCI(toStr);

        if (from is null || to is null)
            throw new UCIParseException(uci);
        
        var promotionType = Piece.TypeFromPromotionLetter(promotionStr ?? "");
        if (promotionType is null && promotionStr is not null)
            throw new UCIParseException(uci);

        return new Move()
        {
            From = (Position)from,
            To = (Position)to,
            Type = promotionType is null ? MoveType.Normal : MoveType.Promotion,
            Promotion = promotionType
        };
    }
    
    public static bool IsUCI(string uci)
    {
        try
        {
            var _ = FromUCI(uci);
            return true;
        }
        catch (UCIParseException)
        {
            return false;
        }
    }

    // Should Move own this? Probably not, but nothing else needs it so... 
    private static string PromotionLetter(PieceType t) => t switch
    {
        PieceType.Queen => "q",
        PieceType.Rook => "r",
        PieceType.Bishop => "b",
        PieceType.Knight => "n",
        _ => throw new ArgumentOutOfRangeException(nameof(t))
    };
}