using ChessEngine.Core;

namespace ChessEngine.Bot;

public class ChessBot
{
    private static readonly int DefaultMaxDepth = 20;

    public PieceColor Maximizer { get; private set; }
    public Engine Context { get; private set; }
    
    public ChessBot(PieceColor color, Engine ctx)
    {
        Maximizer = color;
        Context = ctx;
    }

    public Move ChooseBest(int depth)
    {
        var mi = BestMove(depth);
        return mi.Move;
    }
    
    public Move ChooseBest()
        => ChooseBest(DefaultMaxDepth);

    internal MoveInfo BestMove(int depth)
    {
        var legal = MoveGeneration.GenerateLegalMoves(Context.Board,Maximizer);
        if (legal.Count == 0)
            throw new InvalidOperationException($"No legal moves for {Maximizer.GetName()}");
        
        var copy = Context.Game.Clone();

        (MoveInfo? Move, float Score) best = (null,float.MinValue);
        foreach (var move in legal)
        {
            copy.Board.ApplyMove(move);
            
            var score = Minimax(copy,true,depth);
            if (score > best.Score)
                best = (move,score);

            copy.Board.UndoLastMove();
        }

        if (best.Move is null)
            throw new InvalidOperationException($"Bot failed to select a valid move (no move found with score greater than 'float.MinValue' ({float.MinValue}))");
        
        return best.Move.Value;
    }
    
    private float Minimax(Game game, bool maximizer, int depth)
    {
        if (depth <= 0)
            return PositionScoring.Evaluate(game,Maximizer);
        if (PositionScoring.IsTerminalState(game))
            return PositionScoring.Evaluate(game,Maximizer);

        var legal = MoveGeneration.GenerateLegalMoves(game.Board,Color(maximizer));
        if (maximizer)
        {
            var max = float.MinValue;
            foreach (var move in legal)
            {
                game.Board.ApplyMove(move);
                var score = Minimax(game,false,depth-1);
                if (score > max)
                    max = score;
                game.Board.UndoLastMove();
            }
            return max;
        }
        else
        {
            var min = float.MaxValue;
            foreach (var move in legal)
            {
                game.Board.ApplyMove(move);
                var score = Minimax(game,true,depth-1);
                if (score < min)
                    min = score;
                game.Board.UndoLastMove();
            }
            return min;
        }
    }

    private PieceColor Color(bool maximizer) => maximizer ? Maximizer : Maximizer.Other();
}