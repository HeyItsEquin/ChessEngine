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
    
    internal IReadOnlyList<MoveInfo> Of(PieceColor color)
        => Moves.Where(mi => mi.PieceColor == color).ToList().AsReadOnly();
    
    internal IReadOnlyList<MoveInfo> White => Of(PieceColor.White);
    internal IReadOnlyList<MoveInfo> Black => Of(PieceColor.Black);

    internal LegalMoveTable(IEnumerable<MoveInfo> moves)
    {
        Moves = moves.ToList().AsReadOnly();
    }
}