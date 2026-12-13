using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

internal class Game
{
    internal Board Board { get; private set; } = new();
    public bool InGame { get; private set; } = false;

    public PieceColor CurrentColor => Board.SideToMove;
    
    internal Dictionary<string,int> SeenBoards { get; private set; } = [];

    public void StartDeferred()
    {
        Board = new Board();
        Board.InitBoard();
        InGame = true;
        SeenBoards = [];
        SeenBoards[FEN.GetPositionKey(Board)] = 1;
    }

    public void EndGame() => InGame = false;
    
    public bool IsCheckmate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsCheckmate(Board, CurrentColor);
    }
    
    public void MakeMove(Move move)
    {
       if (!InGame || !Board.Initialized) return; 
       
       Board.TryApplyMove(move, out var _);
       AddSeenBoardState();
    }
    
    public bool TryMakeMove(Move move, out MoveInfo applied, out MoveError reason)
    {
        reason = MoveError.None;
        applied = default;
        if (!InGame || !Board.Initialized)
        {
            reason = MoveError.GameNotRunning;
            return false;
        }
        
        var res = Board.TryApplyMove(move,out applied,out reason);
        if (res) AddSeenBoardState();
        return res;
    }
    
    private void AddSeenBoardState()
    {
        var currentState = FEN.GetPositionKey(Board);
        if (SeenBoards.ContainsKey(currentState))
            SeenBoards[currentState]++;
        else
            SeenBoards[currentState] = 1;
    }

    internal void UseBoard(Board b)
    {
        Board = b;
        SeenBoards = [];
        SeenBoards[FEN.GetPositionKey(b)] = 1;
    }

    public void DrawBoard()
    {
        if (InGame && Board.Initialized)
            Console.WriteLine(Board + "\n");
    }

    public static string ColorStr(PieceColor color)
        => color == PieceColor.White ? "White" : "Black";
    
    public IEnumerable<(Position Position, Piece? Piece)> GetBoard()
    {
        for (var y = 1; y <= 8; y++)
        for (var x = 1; x <= 8; x++)
        {
            var pos = new Position(x,y);
            yield return (pos, Board.PieceAt(pos));
        }
    }
}