using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

internal enum DrawType
{
    None,
    Stalemate,
    InsufficientMaterial,
    ThreefoldRepitition,
    FivefoldRepitition,
    FiftyMoveRule,
    SeventyFiveMoveRule
}
internal static class DrawChecker
{
    public static DrawType IsDraw(Game g)
    {
        if (!g.InGame || !g.Board.Initialized) return DrawType.None;

        var b = g.Board;

        if (MoveGeneration.IsStalemate(b,b.SideToMove))
            return DrawType.Stalemate;
        
        if (b.HalfMoves >= 150) return DrawType.SeventyFiveMoveRule;
        
        if (IsFivefoldRepitition(g)) return DrawType.FivefoldRepitition;

        if (IsDeadPosition(b)) return DrawType.InsufficientMaterial;
        
        if (IsThreefoldRepitition(g)) return DrawType.ThreefoldRepitition;
        if (b.HalfMoves >= 100) return DrawType.FiftyMoveRule;

        return DrawType.None;
    }

    public static string DrawReason(DrawType type) => type switch
    {
        DrawType.Stalemate => "Stalemate",
        DrawType.InsufficientMaterial => "Insufficient Material",
        DrawType.ThreefoldRepitition => "Threefold Repetition",
        DrawType.FivefoldRepitition => "Fivefold Repetition",
        DrawType.FiftyMoveRule => "Fifty move rule",
        DrawType.SeventyFiveMoveRule => "Seventy-five move rule",
        _ => "Unknown"
    };

    private static bool IsThreefoldRepitition(Game g)
    {
        var current = FEN.GetPositionKey(g.Board);
        if (g.SeenBoards.TryGetValue(current,out var count))
            return count >= 3;
        else
            return false;
    }
    private static bool IsFivefoldRepitition(Game g)
    {
        var current = FEN.GetPositionKey(g.Board);
        if (g.SeenBoards.TryGetValue(current,out var count))
            return count >= 5;
        else
            return false;
    }

    private record struct PerSideFacts(
        bool HasHeavyMaterial,
        int Minor,
        int Knights,
        int Bishops,
        int BishopsOnLight,
        int BishopsOnDark
    );
    private static bool IsDeadPosition(Board b)
    {
        var whiteFacts = GetFacts(b,PieceColor.White);
        var blackFacts = GetFacts(b,PieceColor.Black);

        if (whiteFacts.HasHeavyMaterial || blackFacts.HasHeavyMaterial)
            return false;

        if (HasNoMaterial(whiteFacts) && HasNoMaterial(blackFacts))
            return true;
        
        if (HasOnlyKnights(whiteFacts) && HasOnlyKnights(blackFacts))
            return true;
        
        if (whiteFacts.Minor != 0 && blackFacts.Minor == 0)
            return true;
        if (blackFacts.Minor != 0 && whiteFacts.Minor == 0)
            return true;
        
        if ((whiteFacts.BishopsOnDark != 0 && whiteFacts.BishopsOnLight == 0) && (blackFacts.BishopsOnDark != 0 && blackFacts.BishopsOnLight == 0) && whiteFacts.Knights+blackFacts.Knights == 0)
            return true;
        if ((whiteFacts.BishopsOnLight != 0 && whiteFacts.BishopsOnDark == 0) && (blackFacts.BishopsOnLight != 0 && blackFacts.BishopsOnDark == 0) && whiteFacts.Knights+blackFacts.Knights == 0)
            return true;

        return false;
    }
    
    private static PerSideFacts GetFacts(Board b, PieceColor c)
    {
        var facts = new PerSideFacts();
        foreach (var pos in b.PiecesRemaining(c))
        {
            var piece = b.PieceAt(pos);
            if (piece.Type == PieceType.None) continue;

            if (piece.Type == PieceType.Pawn || piece.Type == PieceType.Rook || piece.Type == PieceType.Queen)
                facts.HasHeavyMaterial = true;
            
            if (piece.Type == PieceType.Knight)
                facts.Knights++;

            if (piece.Type == PieceType.Bishop)
            {
                facts.Bishops++;
                if (pos.IsLightSquare())
                    facts.BishopsOnLight++;
                else
                    facts.BishopsOnDark++;
            }
        }
        facts.Minor = facts.Knights+facts.Bishops;
        return facts;
    }

    private static bool HasNoMaterial(PerSideFacts facts)
        => facts.Knights+facts.Bishops == 0;
    private static bool HasOnlyKnights(PerSideFacts facts)
        => facts.Knights != 0 && facts.Bishops == 0;
}