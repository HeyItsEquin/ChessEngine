using ChessEngine.Core;

namespace ChessEngine.Bot;

public class ChessBot
{
    private static readonly int DefaultMaxDepth = 4;

    public PieceColor Maximizer { get; private set; }
    public Engine Context { get; private set; }
    
    public ChessBot(PieceColor color, Engine ctx)
    {
        Maximizer = color;
        Context = ctx;
    }

    public async Task<Move> ChooseBestAsync(int depth)
    {
        return await Task.Run(() => BestMove(depth).Move);
    }
    
    public async Task<Move> ChooseBestAsync()
        => await ChooseBestAsync(DefaultMaxDepth);

    public Move ChooseBest(int depth) => BestMove(depth).Move;
    
    public Move ChooseBest() => ChooseBest(DefaultMaxDepth);

    internal MoveInfo BestMove(int depth)
    {
        var legal = SortedLegalMoves(Context.Board,Maximizer);
        if (legal.Count == 0)
            throw new InvalidOperationException($"No legal moves for {Maximizer.GetName()}");
        
        var copy = Context.Game.Clone();

        (MoveInfo? Move, float Score) best = (null,float.NegativeInfinity);
        foreach (var move in legal)
        {
            copy.Board.ApplyMove(move);
            
            var score = Minimax(copy,false,depth,float.NegativeInfinity,float.PositiveInfinity);
            if (score > best.Score)
                best = (move,score);
            
            copy.Board.UndoLastMove();
        }

        if (best.Move is null)
            throw new InvalidOperationException("Bot failed to select a valid move");
        
        return best.Move.Value;
    }
    
    private float Minimax(Game game, bool maximizer, int depth, float alpha, float beta)
    {
        if (ShouldStop(game,depth))
            return ScoreBoardState(game,depth);

        var legal = SortedLegalMoves(game.Board,Color(maximizer));
        if (legal.Count == 0)
            return game.IsCheckmate() ? ScoreCheckmate(maximizer,depth) : 0;

        if (maximizer)
        {
            var max = float.NegativeInfinity;
            foreach (var move in legal)
            {
                game.Board.ApplyMove(move);
                var score = Minimax(game,false,depth-1,alpha,beta);
                game.Board.UndoLastMove();
                
                if (score > max) max = score;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
            return max;
        }
        else
        {
            var min = float.PositiveInfinity;
            foreach (var move in legal)
            {
                game.Board.ApplyMove(move);
                var score = Minimax(game,true,depth-1,alpha,beta);
                game.Board.UndoLastMove();
                
                if (score < min) min = score;
                if (score < beta) beta = score;
                if (beta <= alpha) break;
            }
            return min;
        }
    }
    
    private bool ShouldStop(Game game, int depth)
    {
        if (depth <= 0)
            return true;
        if (PositionScoring.IsTerminalState(game))
            return true;
        return false;
    }
    
    private float ScoreBoardState(Game game, int depth)
    {
        if (game.IsCheckmate())
            return ScoreCheckmate(game.CurrentColor == Maximizer, depth);
        return PositionScoring.Evaluate(game,Maximizer);
    }

    private float ScoreCheckmate(bool maximizer, int depth)
    {
        var b = maximizer ? -100000 : 100000;
        return b > 0 ? b + depth : b - depth;
    }

    private List<MoveInfo> SortedLegalMoves(Board board, PieceColor color)
        => PositionScoring.SortLegalMoves(MoveGeneration.GenerateLegalMoves(board,color));

    private PieceColor Color(bool maximizer) => maximizer ? Maximizer : Maximizer.Other();
}