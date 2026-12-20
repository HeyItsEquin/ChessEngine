#pragma warning disable CS1591
namespace ChessEngine.Core;

/// <summary>
/// The status of the current engine
/// </summary>
public enum GameStatus
{
    NotStarted,
    Running,
    Finished
}
/// <summary>
/// The outcome of the current engine's game, if the game is not over, the proper value is None
/// </summary>
public enum GameOutcome
{
    None,
    Checkmate,
    Stalemate,
    DrawInsufficientMaterial,
    DrawThreefoldRepetition,
    DrawFivefoldRepetition,
    DrawFiftyMoveRule,
    DrawSeventyFiveMoveRule
}
/// <summary>
/// Draws that can be claimed rather than automatically force the game to end
/// </summary>
public enum ClaimableDrawType
{
    ThreefoldRepetition,
    FiftyMoveRule
}

/// <summary>
/// Extension methods for the various enums in <code>ChessEngine.Core</code>
/// </summary>
public static class EngineEnumExtensions
{
    /// <summary>
    /// Converts a MoveError to a user-friendly string
    /// </summary>
    /// <returns>A user-friendly string representing the MoveError</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the MoveError is not a valid enum member
    /// </exception>
    public static string Describe(this MoveError err) => err switch
    {
        MoveError.None => "None",
        MoveError.IllegalMove => "Illegal Move",
        MoveError.InvalidUci => "Invalid UCI string",
        MoveError.MissingPromotion => "Missing promotion specifier",
        MoveError.GameNotRunning => "Game not running",
        _ => throw new ArgumentOutOfRangeException(nameof(err))
    };

    /// <summary>
    /// Converts a GameOutcome to a user-friendly string
    /// </summary>
    /// <returns>A user-friendly string representing the game outcome</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when this GameOutcome is not a valid enum member
    /// </exception>
    public static string Describe(this GameOutcome outcome) => outcome switch
    {
        GameOutcome.None => "None",
        GameOutcome.Checkmate => "Checkmate",
        GameOutcome.Stalemate => "Stalemate",
        GameOutcome.DrawInsufficientMaterial => "Insufficient Material",
        GameOutcome.DrawThreefoldRepetition => "Threefold Repetition",
        GameOutcome.DrawFivefoldRepetition => "Fivefold Repetition",
        GameOutcome.DrawFiftyMoveRule => "Fifty move rule",
        GameOutcome.DrawSeventyFiveMoveRule => "Seventy-five move rule",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome))
    };
    
    /// <summary>
    /// Returns the name of this color
    /// </summary>
    /// <returns>The name of this PieceColor (either 'White' or 'Black')</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when this PieceColor is not a valid enum member
    /// </exception>
    public static string GetName(this PieceColor clr) => clr switch
    {
        PieceColor.White => "White",
        PieceColor.Black => "Black",
        _ => throw new ArgumentOutOfRangeException(nameof(clr))
    };
    
    /// <summary>
    /// Returns the opposite of this piece color (i.e., black if white, white if black)
    /// </summary>
    /// <returns>PieceColor.White if this is PieceColor.Black, PieceColor.Black if this is PieceColor.White</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when this PieceColor is not a valid enum member
    /// </exception>
    public static PieceColor Other(this PieceColor clr) => clr switch
    {
        PieceColor.White => PieceColor.Black,
        PieceColor.Black => PieceColor.White,
        _ => throw new ArgumentOutOfRangeException(nameof(clr))
    };

    /// <summary>
    /// Finds the proper home rank of a piece of the specified color
    /// </summary>
    /// <param name="clr">The color of the piece</param>=
    /// <param name="piece">The type of piece to find the home rank for</param>
    /// <returns>A number representing the home rank of a piece of this color and the specified type</returns>
    public static int HomeRank(this PieceColor clr, PieceType piece) => piece switch
    {
        PieceType.Pawn => clr == PieceColor.White ? 2 : 7,
        _ => clr == PieceColor.White ? 1 : 8
    };
}

/// <summary>
/// A result type representing the outcome of an attempted move
/// </summary>
public readonly record struct MoveOutcome
{
    /// <summary>
    /// Whether or not the move succeeded
    /// </summary>
    public bool Success { get; init; }
    /// <summary>
    /// The move that the engine actually applied, if applicable
    /// </summary>
    /// <value>A MoveInfo struct representing the move that the engine applied, or null if the move failed</value>
    public MoveInfo? Applied { get; init; }
    /// <summary>
    /// If the move failed to apply, the general reason why
    /// </summary>
    /// <value>A MoveError value representing the general reason the move failed to apply, is IllegalMove for a generic error</value>
    public MoveError Reason { get; init; }

    /// <summary>
    /// Implicit boolean cast, to allow for the following pattern:
    /// <code>if (TryGetX()) { // Do something... }</code>
    /// </summary>
    public static implicit operator bool(MoveOutcome outcome) => outcome.Success;
}

/// <summary>
/// The Chess Engine. This is the class you will use to interact with the API and run a game
/// </summary>
public sealed class Engine
{
    private readonly Game _game;

    private Engine(Game game) => _game = game;
    
    internal Board Board => _game.Board;
    internal Game Game => _game;

    /// <summary>
    /// Creates a new engine with a running game
    /// </summary>
    public static Engine CreateNewGame()
    {
        var g = new Game();
        g.StartDeferred();
        var engine = new Engine(g)
        {
            Status = GameStatus.Running
        };
        return engine;
    }
    
    /// <summary>
    /// Creates a new engine with an initial board state represented by an FEN string
    /// </summary>
    /// <param name="fen">The FEN string that represents the initial board state</param>
    public static Engine CreateFromFen(string fen)
    {
        var g = new Game();
        g.StartDeferred();
        g.UseBoard(Core.Fen.Parse(fen));
        var engine = new Engine(g)
        {
            Status = GameStatus.Running
        };
        engine.UpdateState();
        return engine;
    }
    
    /// <summary>
    /// Attempts to create a new Engine with an initial board state represented by an FEN string
    /// </summary>
    /// <param name="fen">The FEN string that represents the initial board state</param>
    /// <param name="engine">An out parameter that is set to the resulting engine, or null if the operation failed</param>
    public static bool TryCreateFromFen(string fen, out Engine? engine)
    {
        try { engine = CreateFromFen(fen); return true; }
        catch (FenParseException) { engine = null; return false; }
    }

    /// <summary>
    /// Converts the current board state into a string in FEN format
    /// </summary>
    public string Fen => Core.Fen.GetFen(_game.Board);

    /// <summary>
    /// The running status of the engine
    /// </summary>
    public GameStatus Status { get; private set; } = GameStatus.NotStarted;
    /// <summary>
    /// The outcome of the current game
    /// </summary>
    public GameOutcome Outcome { get; private set; } = GameOutcome.None;
    /// <summary>
    /// The color of the winner of the game, or null if it is not finished
    /// </summary>
    public PieceColor? Winner { get; private set; }
    /// <summary>
    /// Whether or not a player can claim a draw
    /// </summary>
    public bool CanClaimDraw => claimableDraw is not null;
    /// <summary>
    /// The color of the current side to move
    /// </summary>
    public PieceColor CurrentColor => _game.CurrentColor;
    /// <summary>
    /// The number of full moves that have been made on the current board
    /// </summary>
    public int FullMoveNumber => _game.Board.Moves;
    
    /// <summary>
    /// The type of draw that can currently be claimed
    /// </summary>
    public ClaimableDrawType? ClaimableDraw => claimableDraw;
    private ClaimableDrawType? claimableDraw;

 
    /// <summary>
    /// Gets a list of every move that has been played in this current instance
    /// </summary>
    public IReadOnlyList<MoveInfo> MoveHistory
        => _game.Board.MoveHistory.AsReadOnly();
    /// <summary>
    /// Gets a list of every legal move on the board for the current color
    /// </summary>
    public IReadOnlyList<MoveInfo> LegalMoves
        => MoveGeneration.GenerateLegalMoves(_game.Board,_game.CurrentColor).AsReadOnly();
    /// <summary>
    /// Gets a list of every legal move that a piece at the specified position can make
    /// </summary>
    public IReadOnlyList<Position> LegalTargets(Position from)
        => LegalMoves.Where(m => m.Move.From == from).Select(m => m.Move.To).Distinct().ToList().AsReadOnly();

    private bool UpdateState()
    {
        var drawType = DrawChecker.IsDraw(_game);

        claimableDraw = Status == GameStatus.Running
            ? DrawChecker.ClaimableDraw(_game)
            : null;
        
        if (Status != GameStatus.Finished)
        {
            var terminal = drawType switch
            {
                DrawType.Stalemate => GameOutcome.Stalemate,
                DrawType.InsufficientMaterial => GameOutcome.DrawInsufficientMaterial,
                DrawType.FivefoldRepitition => GameOutcome.DrawFivefoldRepetition,
                DrawType.SeventyFiveMoveRule => GameOutcome.DrawSeventyFiveMoveRule,
                _ => GameOutcome.None
            };
            
            if (terminal != GameOutcome.None) { Outcome = terminal; Status = GameStatus.Finished; }
            
            if (_game.IsCheckmate())
            {
                Outcome = GameOutcome.Checkmate;
                Status = GameStatus.Finished;
                Winner = _game.CurrentColor.Other();
            }
        }
        
        if (Status != GameStatus.Finished) return false;
        claimableDraw = null;
        _game.EndGame();
        if (gameEndedInvoked) return false;
        gameEndedInvoked = true;
        return true;
    }

    /// <summary>
    /// Attempts to claim the specified draw
    /// </summary>
    public void ClaimDraw(ClaimableDrawType type)
    {
        // TODO: Add proper failure indication to this
        if (Status != GameStatus.Running) return;
        if (type != claimableDraw) return;
        Outcome = type == ClaimableDrawType.ThreefoldRepetition
            ? GameOutcome.DrawThreefoldRepetition
            : GameOutcome.DrawFiftyMoveRule;
        claimableDraw = null;
        Status = GameStatus.Finished;
        if (UpdateState()) GameEnded?.Invoke(Outcome,Winner);
    }

    /// <summary>
    /// Attempts to make a move on the current board
    /// </summary>
    /// <param name="move">The move to be attempted</param>
    /// <returns>A MoveOutcome object representing the result of the attempt</returns>
    public MoveOutcome TryMove(Move move)
    {
        var result = _game.TryMakeMove(move, out var applied, out var reason);
        if (result)
        {
            var ended = UpdateState();
            MoveApplied?.Invoke(applied);
            if (ended) GameEnded?.Invoke(Outcome,Winner);
        }
        return new() { Success = result, Applied = result ? applied : null, Reason = reason };
    }

    /// <summary>
    /// Attempts to make a move on the current board
    /// </summary>
    /// <param name="from">The position the moving piece should start from</param>
    /// <param name="to">The position the moving piece shoud end at</param>
    /// <param name="promotion">The piece that the moving piece should be promoted to if the move is a promotion</param>
    /// <returns>A MoveOutcome object representing the result of the attempt</returns>
    public MoveOutcome TryMove(Position from, Position to, PieceType promotion)
        => TryMove(new Move { From = from, To = to, Promotion = promotion });

    /// <summary>
    /// Attempts to make a move on the current board
    /// </summary>
    /// <param name="from">The position the moving piece should start from</param>
    /// <param name="to">The position the moving piece shoud end at</param>
    /// <returns>A MoveOutcome object representing the result of the attempt</returns>
    public MoveOutcome TryMove(Position from, Position to)
        => TryMove(from,to,PieceType.None);

    /// <summary>
    /// Attempts to make a move on the current board
    /// </summary>
    /// <param name="uci">A UCI string representing the move to be attempted</param>
    /// <returns>A MoveOutcome object representing the result of the attempt</returns>
    public MoveOutcome TryMoveUci(string uci)
    {
        try { return TryMove(Move.FromUCI(uci)); }
        catch (UCIParseException)
        {
            return new() { Success = false, Applied = null, Reason = MoveError.InvalidUci };
        }
    }

    /// <summary>
    /// Finds a piece on the board
    /// </summary>
    /// <param name="p">The position to search for a piece</param>
    /// <returns>The piece found at the specified position, or a piece with PieceType.None if nothing was found</returns>
    public Piece PieceAt(Position p) => _game.Board.PieceAt(p);
    
    /// <summary>
    /// Raised when a move is successfully applied <br/>
    /// The info of the applied move is passed
    /// </summary>
    public event Action<MoveInfo>? MoveApplied;
    
    private bool gameEndedInvoked = false;
    
    /// <summary>
    /// Raised when the running game comes to an end <br/>
    /// The outcome of the game and the color of the winner is passed
    /// </summary>
    public event Action<GameOutcome,PieceColor?>? GameEnded;
}