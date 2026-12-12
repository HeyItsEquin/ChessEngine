using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public enum GameStatus
{
    Inactive,
    Running,
    Checkmate,
    Draw
}
public enum GameOutcome
{
    None,
    Checkmate,
    Stalemate,
    InsufficientMaterial,
    ThreefoldRepetition,
    FivefoldRepetition,
    FiftyMoveRule,
    SeventyFiveMoveRule
}

public sealed class Engine
{
    private readonly Game _game;

    private Engine(Game game) => _game = game;

    public static Engine CreateNewGame()
    {
        var g = new Game();
        g.StartDeferred();
        return new Engine(g);
    }
    
    public static Engine CreateFromFen(string fen)
    {
        var g = new Game();
        g.UseBoard(FEN.Parse(fen));
        return new Engine(g);
    }
    
    public static bool TryCreateFromFen(string fen, out Engine? engine)
    {
        try { engine = CreateFromFen(fen); return true; }
        catch (FenParseException) { engine = null; return false; }
    }

    public GameStatus Status { get; private set; } = GameStatus.Inactive;
    public GameOutcome Outcome { get; private set; } = GameOutcome.None;
    public PieceColor CurrentColor => _game.CurrentColor;
    public int FullMoveNumber => _game.Board.Moves;

    public IReadOnlyList<Move> LegalMoves
        => MoveGeneration.GenerateLegalMoves(_game.Board,_game.CurrentColor);
    public IReadOnlyList<Position> LegalTargets(Position from)
        => LegalMoves.Where(m => m.From == from).Select(m => m.To).ToList();

    public bool TryMove(Position from, Position to, out string? reason, PieceType? promotion = null)
        => _game.TryMakeMove(new Move { From = from, To = to, Promotion = promotion }, out reason);
    
    public bool TryMoveUci(string uci, out string? reason)
        => _game.TryMakeMove(Move.FromUCI(uci), out reason);

    public Piece? PieceAt(Position p) => _game.Board.PieceAt(p);
    public IReadOnlyList<Piece?> GetRank(int rank) => _game.Board.GetRank(rank).ToList();

    public IEnumerable<(Position Position, Piece? Piece)> GetBoard()
        => _game.GetBoard();
    
    public void UseFen(string fen)
        => _game.UseBoard(FEN.Parse(fen));

    // public event Action<Move>? MoveApplied;
    // public event Action<GameStatus>? GameEnded;
}