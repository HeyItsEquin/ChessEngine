using ChessEngine.Core;
using ChessEngine.Bot;

namespace ChessEngine.App;

public class Program
{
    public static void Main()
    {
        // var repl = new ChessRepl();
        // repl.Start();
        var eng = Engine.CreateNewGame();
        var bot = new ChessBot(PieceColor.Black,eng);
        
        eng.TryMoveUci("e2e4");
        
        for (int i = 1; i <= 5; i++)
        {
            Console.WriteLine($"Running Test Depth {i}");
            var start = DateTime.Now;
            var move = bot.ChooseBest(i);
            Console.WriteLine($"    Finished: chose {move.Uci}, took {(DateTime.Now-start).TotalSeconds}s\n");
        }
    }
}