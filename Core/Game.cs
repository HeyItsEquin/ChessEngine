using System.Drawing;
using System.Dynamic;
using ChessEngine.Cli;
using ChessEngine.Core.Pieces;
using Pastel;

namespace ChessEngine.Core;

public enum LogLevel
{
    Info,
    Error
}

public class Game
{
    private string? LastOutput;
    
    private List<string> outputBuffer = [];
    
    public Board Board { get; private set; } = new();
    public bool InGame { get; private set; } = false;

    public PieceColor CurrentColor { get; set; } = PieceColor.White;

    public void StartDeferred()
    {
        Board = new Board();
        Board.InitBoard();
        CurrentColor = PieceColor.White;
        InGame = true;
    }
    
    public bool IsCheckmate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsCheckmate(Board, CurrentColor);
    }
    
    public bool IsStalemate()
    {
        return InGame && Board.Initialized && MoveGeneration.IsStalemate(Board, CurrentColor);
    }

    public void Start()
    {
        Board = new Board();
        Board.InitBoard();
        var currentColor = PieceColor.White;
        InGame = true;

        while (true)
        {
            Clear();
            DrawBoard();
            
            WriteLogs();

            if (MoveGeneration.IsCheckmate(Board, currentColor))
            {
                Log("Checkmate!");
                break;
            }
            if (MoveGeneration.IsStalemate(Board, currentColor))
            {
                Log("Draw!");
                break;
            }

            var input = new Prompt($"({(currentColor == PieceColor.White ? "W" : "B")}) > ").GetInput().Trim().ToLower();
            if (input == string.Empty) continue;
            Move move;

            try
            {
                move = Move.FromUCI(input);
            }
            catch (UCIParseException p)
            {
                Log(p.Message, LogLevel.Error);
                continue;
            }
            
            var legal = Board.FindLegalMove(move, currentColor);
            if (legal is null)
            {
                var reason = Board.GetLastInvalidReason();
                if (reason is not null)
                    Log($"Illegal Move\n{reason}", LogLevel.Error);
                else
                    Log("Illegal Move", LogLevel.Error);
                continue;
            }

            Board.ApplyMove(legal.Value);
            currentColor = Board.SideToMove;
        }
        
        Console.Clear();
        Console.WriteLine(Board + "\n");

        if (LastOutput != null)
            Console.WriteLine(LastOutput);
        
        Getch();
    }
    
    public void MakeMove(Move move)
    {
       if (!InGame || !Board.Initialized) return; 
       
       Board.ApplyMove(move);
    }

    private void Clear() => Console.Clear();

    public void DrawBoard()
    {
        if (InGame && Board.Initialized)
            Console.WriteLine(Board + "\n");
    }

    public string ColorStr(PieceColor color)
        => color == PieceColor.White ? "White" : "Black";

    private void Getch()
    {
        Console.Write("Press any key to continue...");
        Console.ReadKey();
    }

    private void WriteLogs()
    {
        foreach (var line in outputBuffer)
            Console.WriteLine(line);
        outputBuffer.Clear();
    }

    private void Log(string message, LogLevel lvl = LogLevel.Info)
    {
        var color = lvl switch
        {
            LogLevel.Error => Color.PaleVioletRed,
            _ => Color.White
        };
        outputBuffer.Add(message.Pastel(color));
    }
}