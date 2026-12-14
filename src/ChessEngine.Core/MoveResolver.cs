namespace ChessEngine.Core;

internal static class MoveResolver
{
    internal static LegalMoveSet Resolve(Board board)
    {
        var moves = MoveGeneration.GenerateLegalMoves(board,board.SideToMove);
        
        return new(moves);
    }
}

internal sealed class LegalMoveSet(List<MoveInfo> moves)
{
    IReadOnlyList<MoveInfo> Moves { get; } = moves;
    public bool TryGet(Position from, Position to, PieceType? promo, out MoveInfo info)
    {
        var m = new Move { From = from, To = to, Promotion = promo ?? PieceType.None };
        foreach (var candidate in Moves)
        {
            if (candidate.Move != m) continue;
            info = candidate;
            return true;
        }
        info = default;
        return false;
    }
}