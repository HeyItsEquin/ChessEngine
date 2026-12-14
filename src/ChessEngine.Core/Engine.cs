namespace ChessEngine.Core;

public enum GameStatus
{
    NotStarted,
    Running,
    Finished
}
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
    /// Returns the name of the PieceColor
    /// </summary>
    /// <returns>The name of this PieceColor (either 'White' or 'Black')</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when this PieceColor is not a valid enum member
    /// </exception>
    public static string Name(this PieceColor clr) => clr switch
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
    /// Finds the proper home rank of a piece of this color
    /// </summary>
    /// <param name="piece">The type of piece to find the home rank for</param>
    /// <returns>A number representing the home rank of a piece of this color and the specified type</returns>
    public static int HomeRank(this PieceColor clr, PieceType piece) => piece switch
    {
        PieceType.Pawn => clr == PieceColor.White ? 2 : 7,
        _ => clr == PieceColor.White ? 1 : 8
    };
}

public readonly record struct MoveOutcome
{
    public bool Success { get; init; }
    public MoveInfo? Applied { get; init; }
    public MoveError Reason { get; init; }

    public static implicit operator bool(MoveOutcome outcome) => outcome.Success;
}

public sealed class Engine
{
    private readonly Game _game;

    private Engine(Game game) => _game = game;

    internal Board Board => _game.Board;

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
    
    public static bool TryCreateFromFen(string fen, out Engine? engine)
    {
        try { engine = CreateFromFen(fen); return true; }
        catch (FenParseException) { engine = null; return false; }
    }

    public string Fen => Core.Fen.GetFen(_game.Board);

    public GameStatus Status { get; private set; } = GameStatus.NotStarted;
    public GameOutcome Outcome { get; private set; } = GameOutcome.None;
    public PieceColor? Winner { get; private set; }
    public bool CanClaimDraw => claimableDraw is not null;
    public PieceColor CurrentColor => _game.CurrentColor;
    public int FullMoveNumber => _game.Board.Moves;
    
    private ClaimableDrawType? claimableDraw;

    public IReadOnlyList<MoveInfo> LegalMoves
        => MoveGeneration.GenerateLegalMoves(_game.Board,_game.CurrentColor);
    public IReadOnlyList<Position> LegalTargets(Position from)
        => LegalMoves.Where(m => m.Move.From == from).Select(m => m.Move.To).Distinct().ToList();

    private bool UpdateState()
    {
        var drawType = DrawChecker.IsDraw(_game);

        // This is so absurdly ugly
        claimableDraw = Status == GameStatus.Running
            ? drawType switch
            {
                DrawType.ThreefoldRepitition => ClaimableDrawType.ThreefoldRepetition,
                DrawType.FiftyMoveRule => ClaimableDrawType.FiftyMoveRule,
                _ => null
            }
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
                Winner = _game.CurrentColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            }
        }
        
        if (Status != GameStatus.Finished) return false;
        claimableDraw = null;
        _game.EndGame();
        if (gameEndedInvoked) return false;
        gameEndedInvoked = true;
        return true;
    }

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

    public MoveOutcome TryMove(Position from, Position to, PieceType promotion)
        => TryMove(new Move { From = from, To = to, Promotion = promotion });

    public MoveOutcome TryMove(Position from, Position to)
        => TryMove(from,to,PieceType.None);

    public MoveOutcome TryMoveUci(string uci)
    {
        try { return TryMove(Move.FromUCI(uci)); }
        catch (UCIParseException)
        {
            return new() { Success = false, Applied = null, Reason = MoveError.InvalidUci };
        }
    }

    public Piece PieceAt(Position p) => _game.Board.PieceAt(p);
    
    public event Action<MoveInfo>? MoveApplied;
    
    private bool gameEndedInvoked = false;
    public event Action<GameOutcome,PieceColor?>? GameEnded;
}