using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public enum LogLevel
{
    Info,
    Error
}

public class Game
{
    public Board Board { get; private set; } = new();
    public bool InGame { get; private set; } = false;

    public PieceColor CurrentColor => Board.SideToMove;
    
    public Dictionary<string,int> SeenBoards { get; private set; } = [];

    public void StartDeferred()
    {
        Board = new Board();
        Board.InitBoard();
        InGame = true;
        SeenBoards = [];
        SeenBoards[FEN.GetPositionKey(Board)] = 1;
    }
    
    public void StartBot(PieceColor botColor)
    {
        
    }

    public void EndGame() => InGame = false;
    
    public bool IsCheckmate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsCheckmate(Board, CurrentColor);
    }
    
    public void MakeMove(Move move)
    {
       if (!InGame || !Board.Initialized) return; 
       
       Board.ApplyMove(move);
       AddSeenBoardState();
    }
    
    public bool TryMakeMove(Move move, out string? reason)
    {
        reason = null;
        if (!InGame || !Board.Initialized) return false;

        var res = Board.TryApplyMove(move,out reason);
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

    public void UseBoard(Board b)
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
}