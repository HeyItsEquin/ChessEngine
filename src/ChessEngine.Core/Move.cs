using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public class UCIParseException(string uci) : ArgumentException($"Failed to parse UCI: '{uci}' is not a valid UCI string");

public enum MoveError { None, IllegalMove, InvalidUci, MissingPromotion, GameNotRunning }

public static class MoveErrorExtensions
{
    public static string Describe(this MoveError err) => err switch
    {
        MoveError.IllegalMove => "Illegal Move",
        MoveError.InvalidUci => "Invalid UCI string",
        MoveError.MissingPromotion => "Missing promotion specifier",
        MoveError.GameNotRunning => "Game not running",
        _ => "??"
    };
}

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
    public PieceType Promotion { get; init; }
    
    public string Uci => $"{From}{To}{(Promotion != PieceType.None ? PromotionLetter(Promotion) : "")}";
    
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
        
        var promotionType = Piece.TypeFromPromotionIndicator(promotionStr ?? "");
        if (promotionType == PieceType.None && promotionStr is not null)
            throw new UCIParseException(uci);

        return new Move()
        {
            From = (Position)from,
            To = (Position)to,
            Promotion = promotionType
        };
    }
    
    public static bool IsUCI(string uci)
    {
        try
        {
            var u = FromUCI(uci);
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

public readonly record struct MoveInfo
{
    public Move Move { get; init; }
    public Position From => Move.From;
    public Position To => Move.To;

    public PieceType PieceType { get; init; }
    public PieceColor PieceColor { get; init; }
    public MoveType Type { get; init; }
    public PieceType CapturedType { get; init; }
    public PieceColor CaptureColor { get; init; }
    public Position? CaptureSquare { get; init; }
    public PieceType PromotionType { get; init; }
    // public bool GivesCheck { get; init; }
    // public bool IsCheckmate { get; init; }
}