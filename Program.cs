using ChessEngine.Cli;
using ChessEngine.Core;

public class Program
{
    public static void Main(string[] args)
    {
        // var fenTestCase = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 4 1";
        var repl = new ChessRepl();
        repl.Start();
    }
}