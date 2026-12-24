namespace ChessEngine.Core;

[Flags] enum CastlingRights { None,WK,WQ,BK,BQ }

internal record struct _BoardState
{
    internal int[] Placement { get; set; }
    internal PieceColor SideToMove { get; set; }
    internal CastlingRights Castling { get; set; }
    internal Position? EnPassant { get; set; }
    internal int HalfMoveClock { get; set; }
    internal int FullMoveNumber { get; set; }
    internal ulong Zobrist { get; set; } // TODO: Implement zobrist hash
}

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

internal sealed class _Board
{
    private readonly CacheSlot<LegalMoveTable> _legalMoves;

    internal _Board()
    {
        _legalMoves = new CacheSlot<LegalMoveTable>(() => Version, BuildLegalMoves);
    }

    internal _BoardState State { get; private set; }
    
    internal long Version { get; private set; }
    private void Touch() => Version++;
    
    private LegalMoveTable BuildLegalMoves()
    {
        // return new(MoveGeneration.GenerateLegalMoves(this,State.SideToMove));
        return new([]);
    }
}