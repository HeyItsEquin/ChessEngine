using ChessEngine.Cli.Infrastructure;
using ChessEngine.Core;
using ChessEngine.Cli.Utils;

namespace ChessEngine.Cli;

public class ChessRepl : Repl
{
    private Game game = new();
    
    private bool manualQuit = false;
    
    private bool threefoldDrawDeclined = false;
    private bool fiftyMoveDrawDeclined = false;

    protected override void OnQuit()
    {
        if (!manualQuit) Getch();   
    }

    protected override void OnRun()
    {
        if (game.InGame)
        {
            if (game.IsCheckmate())
            {
                WriteLine("Checkmate!");
                game.EndGame();
            }
            
            var drawResult = DrawChecker.IsDraw(game);
            if (drawResult == DrawType.FiftyMoveRule || drawResult == DrawType.ThreefoldRepitition)
            {
                if (GetDrawClaimResult(drawResult))
                {
                    WriteLine($"It's a draw! ({DrawChecker.DrawReason(drawResult)})");
                    game.EndGame();
                }
                else
                {
                    if (drawResult == DrawType.ThreefoldRepitition)
                        threefoldDrawDeclined = true;
                    if (drawResult == DrawType.FiftyMoveRule)
                        fiftyMoveDrawDeclined = true;
                }
            }
            else if (drawResult != DrawType.None)
            {
                WriteLine($"It's a draw! ({DrawChecker.DrawReason(drawResult)})");
                game.EndGame();
            }
        }
        else
        {
            threefoldDrawDeclined = false;
            fiftyMoveDrawDeclined = false;
        }
    }

    private bool GetDrawClaimResult(DrawType type)
    {
        if (type == DrawType.ThreefoldRepitition && threefoldDrawDeclined)
            return false;
        if (type == DrawType.FiftyMoveRule && fiftyMoveDrawDeclined)
            return false;

        if (type == DrawType.ThreefoldRepitition)
            Console.WriteLine("The board has reached this same state 3 times before");
        if (type == DrawType.FiftyMoveRule)
            Console.WriteLine("Fifty moves have been played by each side without a capture or pawn movement");
        Console.Write("Would you like to claim a draw? [y/n] (default: n) > ");
        
        var res = Console.ReadKey();
        Console.Clear();
        PersistentDisplay();
        return res.Key == ConsoleKey.Y;
    }

    protected override void Evaluate(string input)
    {
        var parts = input.Split(" ", StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 1) return;
        
        var verb = parts[0].Trim();
        if (!CommandRegistry.TryGetCommand(verb, out var command))
        {

            WriteLine($"Command not found: '{verb}'".Colored(SemanticColor.Error));
            if (Move.IsUCI(verb))
                WriteLine($"Did you mean 'move {verb}'?".Colored(SemanticColor.Error));
            return;
        }
        
        try
        {
            var res = command!.Invoke(verb,parts[1..].ToList(),game);
            if (res.Result == ResultType.ShouldExit) Exit();
            
            var outStr = res.Result == ResultType.Failure ? res.Message.Colored(SemanticColor.Error) : res.Message;
            
            if (!res.Message.IsWhiteSpace())
                WriteLine(outStr);
        }
        catch (ArgumentException e)
        {
            WriteLine("Failed to execute command:".Colored(SemanticColor.Error));
            WriteLine(e.Message.Colored(SemanticColor.Error));
        }
    }
    
    private void Exit()
    {
        Running = false;
        manualQuit = true;
    }

    protected override void PersistentDisplay()
    {
        if (game.InGame)
            game.DrawBoard();
    }

    protected override string Prompt()
    {
        var promptStr = game.InGame ? $"[{Game.ColorStr(game.CurrentColor)}] > " : "> ";
        return new Prompt(promptStr).GetInput();
    }
}