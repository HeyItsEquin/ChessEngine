using ChessEngine.Cli;

namespace ChessEngine.App;

public class Program
{
    public static void Main()
    {
        var repl = new ChessRepl();
        repl.Start();
    }
}