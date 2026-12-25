using ChessEngine.Core;

namespace ChessEngine.Bot;

internal interface IEvaluator
{
    public float Evaluate(_Board board);
    
    public List<MoveInfo> SortMoves(List<MoveInfo> moves);
}