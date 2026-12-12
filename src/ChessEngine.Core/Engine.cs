using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public class DrawClaimException(string msg) : Exception(msg);

public enum GameStatus
{
    Inactive,
    Running,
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

    public GameStatus Status { get; private set; } = GameStatus.Inactive;
    public GameOutcome Outcome { get; private set; } = GameOutcome.None;
    public bool CanClaimDraw => Status == GameStatus.Running && (Outcome == GameOutcome.DrawThreefoldRepetition || Outcome == GameOutcome.DrawFiftyMoveRule);
    public PieceColor CurrentColor => _game.CurrentColor;
    public int FullMoveNumber => _game.Board.Moves;

    public IReadOnlyList<MoveInfo> LegalMoves
        => MoveGeneration.GenerateLegalMoves(_game.Board,_game.CurrentColor);
    public IReadOnlyList<Position> LegalTargets(Position from)
        => LegalMoves.Where(m => m.Move.From == from).Select(m => m.Move.To).ToList();

    private void UpdateState()
    {
        var drawType = DrawChecker.IsDraw(_game);
        if (drawType != DrawType.None)
        {
            if (drawType != DrawType.ThreefoldRepitition && drawType != DrawType.FiftyMoveRule)
                Status = GameStatus.Inactive;
            Outcome = drawType switch
            {
                DrawType.Stalemate => GameOutcome.Stalemate,
                DrawType.InsufficientMaterial => GameOutcome.DrawInsufficientMaterial,
                DrawType.ThreefoldRepitition => GameOutcome.DrawThreefoldRepetition,
                DrawType.FivefoldRepitition => GameOutcome.DrawFivefoldRepetition,
                DrawType.FiftyMoveRule => GameOutcome.DrawFiftyMoveRule,
                DrawType.SeventyFiveMoveRule => GameOutcome.DrawSeventyFiveMoveRule,
                _ => GameOutcome.None
            };
        }
        
        if (_game.IsCheckmate())
        {
            Status = GameStatus.Inactive;
            Outcome = GameOutcome.Checkmate;
        }
        
        if (Status == GameStatus.Inactive)
        {
            _game.EndGame();
            GameEnded?.Invoke(Outcome);
        }
    }

    public void ClaimDraw(ClaimableDrawType type)
    {
        if (type == ClaimableDrawType.ThreefoldRepetition && Outcome != GameOutcome.DrawThreefoldRepetition)
            throw new DrawClaimException("Cannot claim draw by threefold repetition because it has not been reached");
        if (type == ClaimableDrawType.FiftyMoveRule && Outcome != GameOutcome.DrawFiftyMoveRule)
            throw new DrawClaimException("Cannot claim draw by fity move rule because it has not been reached");
        Status = GameStatus.Inactive;
        UpdateState();
    }

    public bool TryMove(Move move, out MoveError reason)
    {
        var result = _game.TryMakeMove(move, out reason);
        if (result)
            MoveApplied?.Invoke(move);
        UpdateState();
        return result;
    }

    public bool TryMove(Move move)
        => TryMove(move, out var _);

    public bool TryMove(Position from, Position to, out MoveError reason)
        => TryMove(new Move { From = from, To = to }, out reason);
    
    public bool TryMove(Position from, Position to, PieceType promotion, out MoveError reason)
        => TryMove(new Move { From = from, To = to, Promotion = promotion }, out reason);
    
    public bool TryMove(Position from, Position to)
        => TryMove(from,to,out var _);

    public bool TryMove(Position from, Position to, PieceType promotion)
        => TryMove(from,to,promotion,out var _);
    
    public bool TryMoveUci(string uci, out MoveError reason)
    {
        try { return TryMove(Move.FromUCI(uci), out reason); }
        catch (UCIParseException) { reason = MoveError.InvalidUci; return false; }
    }
    
    public bool TryMoveUci(string uci)
        => TryMoveUci(uci, out var _);

    public Piece? PieceAt(Position p) => _game.Board.PieceAt(p);
    
    public event Action<Move>? MoveApplied;
    public event Action<GameOutcome>? GameEnded;
}