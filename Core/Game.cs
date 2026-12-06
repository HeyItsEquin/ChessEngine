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

    public void StartDeferred()
    {
        Board = new Board();
        Board.InitBoard();
        InGame = true;
    }
    
    public void StartBot(PieceColor botColor)
    {
        
    }

    public void EndGame() => InGame = false;
    
    public bool IsCheckmate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsCheckmate(Board, CurrentColor);
    }
    
    public bool IsStalemate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsStalemate(Board, CurrentColor);
    }
    
    public void MakeMove(Move move)
    {
       if (!InGame || !Board.Initialized) return; 
       
       Board.ApplyMove(move);
    }

    public void UseBoard(Board b)
        => Board = b;

    public void DrawBoard()
    {
        if (InGame && Board.Initialized)
            Console.WriteLine(Board + "\n");
    }

    public static string ColorStr(PieceColor color)
        => color == PieceColor.White ? "White" : "Black";
}