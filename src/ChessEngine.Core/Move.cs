namespace ChessEngine.Core;

/// <summary>
/// An exception to be thrown when a uci string is invalid in some way
/// </summary>
public class UCIParseException(string uci) : ArgumentException($"Failed to parse UCI: '{uci}' is not a valid UCI string");

/// <summary>
/// Possible issues that could arise when attempting a move
/// </summary>
public enum MoveError
{
    /// <summary>
    /// Nothing went wrong, the move completed successfully
    /// </summary>
    None,
    /// <summary>
    /// The Move was illegal for some reason
    /// </summary>
    IllegalMove,
    /// <summary>
    /// The provided UCI string was not valid
    /// </summary>
    InvalidUci,
    /// <summary>
    /// The move was missing a promotion declaration
    /// </summary>
    MissingPromotion,
    /// <summary>
    /// A move was attempted while there was no running game
    /// </summary>
    GameNotRunning
}

/// <summary>
/// Types of moves that can be made (i.e., en passant, promotion, etc.)
/// </summary>
public enum MoveType
{
    /// <summary>
    /// A normal move
    /// </summary>
    Normal,
    /// <summary>
    /// A pawn moving two squares from its home rank
    /// </summary>
    DoublePawnPush,
    /// <summary>
    /// A pawn capturing another pawn that just moved two squares past it
    /// </summary>
    EnPassant,
    /// <summary>
    /// A castle on the King's side
    /// </summary>
    CastleKingSide,
    /// <summary>
    /// A castle on the Queen's side
    /// </summary>
    CastleQueenSide,
    /// <summary>
    /// A pawn promoting to another piece
    /// </summary>
    Promotion
}

/// <summary>
/// A structure representing the geometry of a move to be passed to the engine
/// </summary>
public readonly record struct Move
{
    /// <summary>
    /// The position to start from (where the piece currently is)
    /// </summary>
    public Position From { get; init; }
    /// <summary>
    /// The position to end at (where the piece is moving to)
    /// </summary>
    public Position To { get; init; }
    /// <summary>
    /// What to promote a pawn to, if the move is a promotion
    /// </summary>
    public PieceType Promotion { get; init; }
    
    /// <summary>
    /// Returns a string representing the UCI notation for the current move
    /// </summary>
    public string Uci => $"{From}{To}{(Promotion != PieceType.None ? PromotionLetter(Promotion) : "")}";
    
    /// <summary>
    /// Converts a UCI string to a Move object
    /// </summary>
    /// <param name="uci">The UCI string that represents the move information</param>
    /// <returns>The corresponding Move for the input string</returns>
    /// <exception cref="UCIParseException">
    /// Thrown when the provided string does not represent a move in UCI notation
    /// </exception>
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
    
    /// <summary>
    /// Determines whether a string is valid UCI notation
    /// </summary>
    /// <param name="uci">The string to check</param>
    /// <returns>Whether or not the string is valid UCI</returns>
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

/// <summary>
/// A structure representing a move that the engine can use <br/>
/// The Move struct represents the geometry of a move (what the move looks like),
/// this represents the proper information regarding that move
/// </summary>
public readonly record struct MoveInfo
{
    /// <summary>
    /// The move geometry that this object references
    /// </summary>
    public Move Move { get; init; }
    /// <summary>
    /// The From position of the referenced move
    /// </summary>
    public Position From => Move.From;
    /// <summary>
    /// The To position of the referenced move
    /// </summary>
    public Position To => Move.To;

    /// <summary>
    /// The PieceType of the piece that this move operates on
    /// </summary>
    public PieceType PieceType { get; init; }
    /// <summary>
    /// The PieceColor of the piece that this move operates on
    /// </summary>
    public PieceColor PieceColor { get; init; }
    /// <summary>
    /// The type of this move
    /// </summary>
    public MoveType Type { get; init; }
    /// <summary>
    /// The PieceType of the piece captured by this move, or PieceType.None if nothing was captured
    /// </summary>
    public PieceType CapturedType { get; init; }
    /// <summary>
    /// The PieceColor of the piece captured by this move, defaults to PieceColor.White if nothing was captured
    /// </summary>
    public PieceColor CaptureColor { get; init; }
    /// <summary>
    /// The square that the piece this move captured existed on, or null if nothing was captured
    /// </summary>
    public Position? CaptureSquare { get; init; }
    /// <summary>
    /// The PieceType this move promotes a pawn to, or PieceType.None if this move is not a promotion
    /// </summary>
    public PieceType PromotionType { get; init; }

    /// <summary>
    /// Whether or not this move puts the opponent's king in check
    /// </summary>
    public bool GivesCheck { get; init; }

    /// <summary>
    /// A Piece object representing the piece that this move operated on
    /// </summary>
    public Piece Piece => new(PieceType,PieceColor);
    
    /// <summary>
    /// A Piece object representing the piece that this move captured (or Piece.None if move is not a capture)
    /// </summary>
    public Piece CapturedPiece => new(CapturedType,CaptureColor);
}