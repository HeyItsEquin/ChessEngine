using ChessEngine.Core;
using ChessEngine.Bot;
using ChessEngine.Cli;

namespace ChessEngine.App;

public class Program
{
    public static void Main()
    {
        var repl = new ChessRepl();
        repl.Start();
        // var eng = Engine.CreateFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
        // var bot = new ChessBot(PieceColor.Black,eng);
        
        // eng.TryMoveUci("e2e4");

        // var mDepth = 6;
        // var lastDiff = 0d;
        // var increaseSum = 0d;

        // for (int i = 1; i <= mDepth; i++)
        // {
        //     Console.Write($"[{i}] ");
        //     var start = DateTime.Now;
        //     var move = bot.ChooseBest(i);
        //     var diff = (DateTime.Now-start).TotalSeconds;
        //     var increase = lastDiff == 0 ? 0 : Math.Round(diff/lastDiff,2);
        //     Console.WriteLine($"chose {move.Uci}, took {diff}s, ~{increase}x increase");
        //     lastDiff = diff;
        //     increaseSum += diff;
        // }
        
        // var avgInc = Math.Round(increaseSum/mDepth,2);
        // Console.WriteLine($"\nAvg. Increase: {avgInc}x");
    }
}