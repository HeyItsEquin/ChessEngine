using ChessEngine.Core.Pieces;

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

public static class GameOutcomeExtensions
{
    public static string ToString(this GameOutcome outcome) => outcome switch
    {
        GameOutcome.Checkmate => "Checkmate",
        GameOutcome.Stalemate => "Stalemate",
        GameOutcome.DrawInsufficientMaterial => "Insufficient Material",
        GameOutcome.DrawThreefoldRepetition => "Threefold Repetition",
        GameOutcome.DrawFivefoldRepetition => "Fivefold Repetition",
        GameOutcome.DrawFiftyMoveRule => "Fifty move rule",
        GameOutcome.DrawSeventyFiveMoveRule => "Seventy-five move rule",
        _ => "??"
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
        g.UseBoard(FEN.Parse(fen));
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

    public string Fen => FEN.GetFen(_game.Board);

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