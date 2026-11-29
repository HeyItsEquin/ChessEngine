using ChessEngine.Cli;
using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public class Game
{
    private string? LastOutput;

    public void Start()
    {
        var board = new Board();
        board.InitBoard();
        var currentColor = PieceColor.White;

        while (true)
        {
            Console.Clear();
            Console.Write(board);

            Console.WriteLine();
            
            if (LastOutput != null)
            {
                Console.WriteLine($"{LastOutput}\n");
                LastOutput = null;
            }

            if (MoveGeneration.IsCheckmate(board, currentColor))
            {
                LastOutput = "Checkmate";
                break;
            }
            if (MoveGeneration.IsStalemate(board, currentColor))
            {
                LastOutput = "Draw";
                break;
            }

            var input = new Prompt($"({(currentColor == PieceColor.White ? "W" : "B")}) > ").GetInput().Trim().ToLower();
            if (input == string.Empty) { LastOutput = null; continue; }
            Move move;

            try
            {
                move = Move.FromUCI(input);
            }
            catch (ArgumentException)
            {
                LastOutput = "Illegal move";
                continue;
            }
            
            var legal = board.FindLegalMove(move, currentColor);
            if (legal is null) { LastOutput = "Illegal move"; continue; }

            board.ApplyMove(legal.Value);
            currentColor = board.SideToMove;
        }
        
        Console.Clear();
        Console.WriteLine(board + "\n");

        if (LastOutput != null)
            Console.WriteLine(LastOutput);
        
        Console.Write("Press any key to continue...");
        Console.ReadKey();
    }
}