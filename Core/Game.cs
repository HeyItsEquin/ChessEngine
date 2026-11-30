using System.Drawing;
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
    
    private Board board = new();

    public void Start()
    {
        board = new Board();
        board.InitBoard();
        var currentColor = PieceColor.White;

        while (true)
        {
            Clear();
            DrawBoard();
            
            WriteLogs();

            if (MoveGeneration.IsCheckmate(board, currentColor))
            {
                Log("Checkmate!");
                break;
            }
            if (MoveGeneration.IsStalemate(board, currentColor))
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
            
            var legal = board.FindLegalMove(move, currentColor);
            if (legal is null)
            {
                var reason = board.GetLastInvalidReason();
                if (reason is not null)
                    Log($"Illegal Move\n{reason}", LogLevel.Error);
                else
                    Log("Illegal Move", LogLevel.Error);
                continue;
            }

            board.ApplyMove(legal.Value);
            currentColor = board.SideToMove;
        }
        
        Console.Clear();
        Console.WriteLine(board + "\n");

        if (LastOutput != null)
            Console.WriteLine(LastOutput);
        
        Getch();
    }
    
    private void Clear() => Console.Clear();

    private void DrawBoard() => Console.WriteLine(board + "\n");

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