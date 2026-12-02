using System.Drawing;
using ChessEngine.Cli.Core;
using ChessEngine.Core;
using Pastel;

namespace ChessEngine.Cli;

public enum ConsoleOutputType
{
    Normal,
    Error
}

public class GameRepl
{
    private Game Game = new();

    private bool shouldRun = false;
    private bool manualQuit = false;

    private List<string> outputBuffer = [];

    public void Start()
    {
        shouldRun = true;
        Game.StartDeferred();

        while (shouldRun)
        {
            Console.Clear();

            Game.DrawBoard();

            WriteOutputLines();
            
            if (Game.IsCheckmate())
            {
                Write("Checkmate!");
                break;
            }
            if (Game.IsStalemate())
            {
                Write("Stalemate!");
                break;
            }

            var input = Read();
            if (input == string.Empty) continue;
            Evaluate(input);
            
            Game.CurrentColor = Game.Board.SideToMove;
        }
        
        if (!manualQuit)
        {
            Console.Clear();
            Game.DrawBoard();

            WriteOutputLines();
            
            Getch();
        }
    }
    
    private void Getch()
    {
        Console.Write("Press any key to continue...");
        Console.ReadKey();
    }
    
    private string Read()
    {
        var promptStr = $"{(Game.InGame ? $"[{Game.ColorStr(Game.CurrentColor)}] " : "")}> ";
        return new Prompt(promptStr).GetInput();
    }
    
    private void Evaluate(string input)
    {
        var parts = input.Split(" ");
        if (parts.Length < 1) return;
        
        var verb = parts[0].Trim();
        if (!CommandRegistry.TryGetCommand(verb, out var command))
        {
            Write($"Command not found: '{verb}'", ConsoleOutputType.Error);
            return;
        }
        try
        {
            var res = command!.Invoke(verb,parts[1..].ToList(),Game);
            if (res.Result == ResultType.ShouldExit) Exit();

            var outputType = res.Result switch
            {
                ResultType.Failure => ConsoleOutputType.Error,
                _ => ConsoleOutputType.Normal
            };
            if (!res.Message.IsWhiteSpace())
                Write(res.Message, outputType);
        }
        catch (ArgumentException e)
        {
            Write("Failed to execute command", ConsoleOutputType.Error);
            Write(e.Message, ConsoleOutputType.Error);
        }
    }
    
    private void Exit()
    {
        shouldRun = false;
        manualQuit = true;
    }

    private void WriteOutputLines()
    {
        foreach (var line in outputBuffer)
            Console.WriteLine(line);
        outputBuffer.Clear();
    }

    private void Write(string message, ConsoleOutputType type = ConsoleOutputType.Normal)
    {
        var color = type switch
        {
            ConsoleOutputType.Error => Color.PaleVioletRed,
            _ => Color.White
        };
        outputBuffer.Add(message.Pastel(color));
    }
}