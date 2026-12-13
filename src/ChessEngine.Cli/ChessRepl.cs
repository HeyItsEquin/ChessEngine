using ChessEngine.Cli.Infrastructure;
using ChessEngine.Core;
using ChessEngine.Cli.Utils;
using ChessEngine.Core.Pieces;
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

        if (game.Status == GameStatus.NotStarted && game.Outcome != GameOutcome.None)
        {
            // Show the board one last time after game end
            DrawBoardBuffered();

            if (game.Outcome == GameOutcome.Checkmate)
                WriteLine("Checkmate!");
            if (game.Outcome != GameOutcome.Checkmate && game.Outcome != GameOutcome.None)
            {
                var drawType = game.Outcome switch
                {
                    GameOutcome.Stalemate => "Stalemate",
                    GameOutcome.DrawInsufficientMaterial => "Insufficient Material",
                    GameOutcome.DrawThreefoldRepetition => "Threefold Repetition",
                    GameOutcome.DrawFivefoldRepetition => "Fivefold Repetition",
                    GameOutcome.DrawFiftyMoveRule => "Fifty Move Rule",
                    GameOutcome.DrawSeventyFiveMoveRule => "Seventy-five Move Rule",
                    _ => "??"
                };
                WriteLine($"It's a draw! ({drawType})");
            }

            game = null;
        }
        
        if (game is not null && game.Status == GameStatus.Running && game.Outcome != GameOutcome.None)
        {
            if (game.Outcome == GameOutcome.DrawThreefoldRepetition && !threefoldDrawDeclined)
            {
                var res = GetDrawClaimResult(game.Outcome);
                if (res)
                    game.ClaimDraw(ClaimableDrawType.ThreefoldRepetition);
                else
                    threefoldDrawDeclined = false;
            }
            
            if (game.Outcome == GameOutcome.DrawFiftyMoveRule && !fiftyMoveDrawDeclined)
            {
                var res = GetDrawClaimResult(game.Outcome);
                if (res)
                    game.ClaimDraw(ClaimableDrawType.FiftyMoveRule);
                else
                    fiftyMoveDrawDeclined = true;
            }
        }
    }

    private bool GetDrawClaimResult(GameOutcome outcome)
    {
        if (outcome == GameOutcome.DrawThreefoldRepetition && threefoldDrawDeclined)
            return false;
        if (outcome == GameOutcome.DrawFiftyMoveRule && fiftyMoveDrawDeclined)
            return false;

        if (outcome == GameOutcome.DrawThreefoldRepetition)
            Console.WriteLine("The board has reached this same state 3 times before");
        if (outcome == GameOutcome.DrawFiftyMoveRule)
            Console.WriteLine("Fifty moves have been played by each side without a capture or pawn movement");
        Console.WriteLine("Would you like to claim a draw? [y/n] (default: n) > ");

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
                game = res.NewEngine;
            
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
        var colorStr = game.CurrentColor == PieceColor.White ? "White" : "Black";
        var promptStr = game.Status == GameStatus.Running ? $"[{colorStr}] > " : "> ";
        return new Prompt(promptStr).GetInput();
    }
}