using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

public class Game
{
    public void Start()
    {
        var board = new Board();
        board.InitBoard();
        var currentColor = PieceColor.White;

        while (true)
        {
            Console.Clear();
            Console.Write(board);

            var legal = MoveGeneration.GenerateLegalMoves(board,currentColor);

            if (MoveGeneration.IsCheckmate(board, currentColor))
            {
                Console.WriteLine("CM");
                break;
            }
            if (MoveGeneration.IsStalemate(board, currentColor))
            {
                Console.WriteLine("DR");
                break;
            }

            var input = Console.ReadLine()?.Trim().ToLower() ?? "";
            if (input is null || input.Length < 4) { Console.WriteLine("IM"); continue; }
            var chosen = legal.FirstOrDefault(m =>
                m.From.ToString() == input[..2] && m.To.ToString() == input[2..]);

            if (chosen.Piece is null) { Console.WriteLine("IM"); continue; }

            board.ApplyMove(chosen);
            currentColor = board.SideToMove;
        }
    }
}