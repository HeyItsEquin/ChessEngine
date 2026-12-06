using ChessEngine.Cli.Core;
using ChessEngine.Core;
using ChessEngine.Core.Utils;

namespace ChessEngine.Cli;

public class ChessRepl : Repl
{
    private Game game = new();
    
    private bool manualQuit = false;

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
            
            if (game.IsStalemate())
            {
                WriteLine("Draw!");
                game.EndGame();
            }
        }
    }

    protected override void Evaluate(string input)
    {
        var parts = input.Split(" ");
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