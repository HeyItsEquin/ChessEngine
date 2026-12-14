using ChessEngine.Cli.Infrastructure;
using ChessEngine.Core;
using ChessEngine.Cli.Utils;
using Pastel;

namespace ChessEngine.Cli;

public class ChessRepl : Repl
{
    private Engine? game;
    
    private bool manualQuit = false;
    
    private bool threefoldDrawDeclined = false;
    private bool fiftyMoveDrawDeclined = false;

    protected override void OnQuit()
    {
        if (!manualQuit) Getch();   
    }

    protected override void OnRun()
    {
        if (game is null)
        {
            threefoldDrawDeclined = false;
            fiftyMoveDrawDeclined = false;
            return;
        }

        if (game.Status == GameStatus.Finished)
        {
            // Show the board one last time after game end
            DrawBoardBuffered();

            if (game.Outcome == GameOutcome.Checkmate)
                WriteLine("Checkmate!");
            else
                WriteLine($"It's a draw! {game.Outcome.Describe()}");

            game = null;
        }
        
        if (game is not null && game.CanClaimDraw)
        {
            if (game.ClaimableDraw == ClaimableDrawType.ThreefoldRepetition && !threefoldDrawDeclined)
            {
                var res = GetDrawClaimResult(game.ClaimableDraw.Value);
                if (res)
                    game.ClaimDraw(ClaimableDrawType.ThreefoldRepetition);
                else
                    threefoldDrawDeclined = true;
            }
            
            if (game.ClaimableDraw == ClaimableDrawType.FiftyMoveRule && !fiftyMoveDrawDeclined)
            {
                var res = GetDrawClaimResult(game.ClaimableDraw.Value);
                if (res)
                    game.ClaimDraw(ClaimableDrawType.FiftyMoveRule);
                else
                    fiftyMoveDrawDeclined = true;
            }
        }
    }

    private bool GetDrawClaimResult(ClaimableDrawType type)
    {
        if (type == ClaimableDrawType.ThreefoldRepetition && threefoldDrawDeclined)
            return false;
        if (type == ClaimableDrawType.FiftyMoveRule && fiftyMoveDrawDeclined)
            return false;

        if (type == ClaimableDrawType.ThreefoldRepetition)
            Console.WriteLine("The board has reached this same state 3 times before");
        if (type == ClaimableDrawType.FiftyMoveRule)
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
            
            if (res.NewEngine is not null)
            {
                game = res.NewEngine;
                threefoldDrawDeclined = false;
                fiftyMoveDrawDeclined = false;
            }
            
            var outStr = res.Result == ResultType.Failure ? res.Message.Colored(SemanticColor.Error) : res.Message;
            
            if (!res.Message.IsWhiteSpace())
                WriteLine(outStr);
            
            if (res.Result == ResultType.ShouldExitGame)
                game = null;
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
        if (game is null)
            return;

        if (game.Status == GameStatus.Running)
            DrawBoard();
    }
    
    private void DrawBoardBuffered()
    {
        if (game is null)
            return;

        for (var y = 8; y >= 1; y--)
        {
            var thisLine = "";
            for (var x = 1; x <= 8; x++)
            {
                var pos = new Position(x,y);
                var sym = game.PieceAt(pos).FenIndicator;
                sym = game.PieceAt(pos).IsNone ? "-".Pastel(ConsoleColor.DarkGray) : sym;
                thisLine += sym;
                thisLine += " ";
            }
            WriteLine(thisLine);
        }
        WriteLine(" ");
    }

    private void DrawBoard()
    {
        if (game is null)
            return;

        for (var y = 8; y >= 1; y--)
        {
            for (var x = 1; x <= 8; x++)
            {
                var pos = new Position(x,y);
                var sym = game.PieceAt(pos).FenIndicator;
                sym = game.PieceAt(pos).IsNone ? "-".Pastel(ConsoleColor.DarkGray) : sym;
                Console.Write(sym);
                Console.Write(" ");
            }
            Console.WriteLine();
        }
        Console.WriteLine();
    }

    protected override string Prompt()
    {
        if (game is null)
            return new Prompt("> ").GetInput();
        var promptStr = game.Status == GameStatus.Running ? $"[{game.CurrentColor.GetName()}] > " : "> ";
        return new Prompt(promptStr).GetInput();
    }
}