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

    public ChessRepl()
        => game = Engine.CreateNewGame();

    protected override void OnQuit()
    {
        if (!manualQuit) Getch();   
    }

    protected override void OnRun()
    {
        if (game is null)
            return;

        if (game.Status != GameStatus.Inactive)
        {
            if (game.Status == GameStatus.Checkmate)
                WriteLine("Checkmate!");
            
            if (game.Status == GameStatus.Draw)
            {
                var drawType = game.Outcome switch
                {
                    GameOutcome.Stalemate => "Stalemate",
                    GameOutcome.InsufficientMaterial => "Insufficient Material",
                    GameOutcome.ThreefoldRepetition => "Threefold Repetition",
                    GameOutcome.FivefoldRepetition => "Fivefold Repetition",
                    GameOutcome.FiftyMoveRule => "Fifty Move Rule",
                    GameOutcome.SeventyFiveMoveRule => "Seventy-five Move Rule",
                    _ => "??"
                };
                
                if (game.Outcome == GameOutcome.FiftyMoveRule || game.Outcome == GameOutcome.ThreefoldRepetition)
                {
                    if (GetDrawClaimResult(game.Outcome))
                        WriteLine($"It's a draw! ({drawType})");
                    else
                    {
                        if (game.Outcome == GameOutcome.ThreefoldRepetition)
                            threefoldDrawDeclined = true;
                        if (game.Outcome == GameOutcome.FiftyMoveRule)
                            fiftyMoveDrawDeclined = true;
                    }
                }
                else if (game.Outcome != GameOutcome.None)
                    WriteLine($"It's a draw! ({drawType})");
            }
        }
        else
        {
            threefoldDrawDeclined = false;
            fiftyMoveDrawDeclined = false;
        }
    }

    private bool GetDrawClaimResult(GameOutcome outcome)
    {
        if (outcome == GameOutcome.ThreefoldRepetition && threefoldDrawDeclined)
            return false;
        if (outcome == GameOutcome.FiftyMoveRule && fiftyMoveDrawDeclined)
            return false;

        if (outcome == GameOutcome.ThreefoldRepetition)
            Console.WriteLine("The board has reached this same state 3 times before");
        if (outcome == GameOutcome.FiftyMoveRule)
            Console.WriteLine("Fifty moves have been played by each side without a capture or pawn movement");
        Console.WriteLine("Would you like to claim a draw? [y/n] (default: n) > ");

        var res = Console.ReadKey();
        Console.Clear();
        PersistentDisplay();
        return res.Key == ConsoleKey.Y;
    }

    protected override void Evaluate(string input)
    {
        if (game is null)
            return;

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
        if (game is null)
            return;

        if (game.Status == GameStatus.Running)
            DrawBoard();
    }
    
    private void DrawBoard()
    {
        if (game is null)
            return;

        for (var y = 8; y >= 1; y--)
        for (var x = 1; x <= 8; x++)
        {
            var pos = new Position(x,y);
            Console.Write(game.PieceAt(pos)?.FenIndicator ?? "-".Pastel(ConsoleColor.Gray));
        }
    }

    protected override string Prompt()
    {
        if (game is null)
            return "";
        var colorStr = game.CurrentColor == PieceColor.White ? "White" : "Black";
        var promptStr = game.Status == GameStatus.Running ? $"[{colorStr}] > " : "> ";
        return new Prompt(promptStr).GetInput();
    }
}