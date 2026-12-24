namespace ChessEngine.Core;

internal sealed class LegalMoveTable
{
    internal IReadOnlyList<MoveInfo> Moves { get; }
    internal MoveInfo? Lookup(Position from, Position to, PieceType promo)
    {
        foreach (var mi in Moves)
        {
            if (mi.From == from && mi.To == to && mi.PromotionType == promo)
                return mi;
        }
        return null;
    }
    
    internal LegalMoveTable(IEnumerable<MoveInfo> moves)
    {
        Moves = moves.ToList().AsReadOnly();
    }
}