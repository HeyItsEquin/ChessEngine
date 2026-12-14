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
        
        if (IsDeadPosition(b)) return DrawType.InsufficientMaterial;
        if (MoveGeneration.IsStalemate(b,b.SideToMove)) return DrawType.Stalemate;
        
        if (b.HalfMoves >= 150) return DrawType.SeventyFiveMoveRule;
        if (IsFivefoldRepitition(g)) return DrawType.FivefoldRepitition;

        return DrawType.None;
    }
    
    public static ClaimableDrawType? ClaimableDraw(Game g)
    {
        if (!g.InGame || !g.Board.Initialized) return null;
        var b = g.Board;

        if (b.HalfMoves >= 100) return ClaimableDrawType.FiftyMoveRule;
        if (IsThreefoldRepitition(g)) return ClaimableDrawType.ThreefoldRepetition;

        return null;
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
        var current = Fen.GetPositionKey(g.Board);
        if (g.SeenBoards.TryGetValue(current, out var count) && count >= 3)
            return true;

        // FIDE 9.2.1.2: Threefold repetition can be claimed if the next move would create the third occurrence
        var legal = MoveGeneration.GenerateLegalMoves(g.Board,g.Board.SideToMove);
        foreach (var mv in legal)
        {
            var copy = g.Board.Clone();
            copy.ApplyMove(mv);
            var nextKey = Fen.GetPositionKey(copy);
            if (g.SeenBoards.TryGetValue(nextKey, out var c) && c >= 2)
                return true;
        }
        return false;
    }
    private static bool IsFivefoldRepitition(Game g)
    {
        var current = Fen.GetPositionKey(g.Board);
        if (g.SeenBoards.TryGetValue(current,out var count))
            return count >= 5;
        else
            return false;
    }

    private static bool IsDeadPosition(Board b)
    {
        return !HasMatingMaterial(b,PieceColor.White)
            && !HasMatingMaterial(b,PieceColor.Black);
    }
    
    private static bool HasMatingMaterial(Board b, PieceColor color)
    {
        int knights = 0;
        bool hasLightBishop = false, hasDarkBishop = false;

        foreach (var pos in b.PiecesRemaining(color))
        {
            var piece = b.PieceAt(pos);
            switch (piece.Type)
            {
                case PieceType.Pawn:
                case PieceType.Rook:
                case PieceType.Queen:
                    return true;
                case PieceType.Knight:
                    knights++;
                    break;
                case PieceType.Bishop:
                    if (pos.IsLightSquare()) hasLightBishop = true;
                    else hasDarkBishop = true;
                    break;
            }
        }

        if (knights > 0)
        {
            if (knights > 1) return true;
            bool opponentCanBlock = false;
            foreach (var pos in b.PiecesRemaining(color.Other()))
            {
                var t = b.PieceAt(pos).Type;
                if (t is PieceType.Pawn or PieceType.Knight or PieceType.Bishop or PieceType.Rook)
                    opponentCanBlock = true;
            }
            return opponentCanBlock;
        }

        if (hasLightBishop || hasDarkBishop)
        {
            if (hasLightBishop && hasDarkBishop) return true;

            bool opponentHasBlocking = false;
            foreach (var pos in b.PiecesRemaining(color.Other()))
            {
                var t = b.PieceAt(pos).Type;
                if (t is PieceType.Pawn or PieceType.Knight or PieceType.Bishop or PieceType.Rook)
                    opponentHasBlocking = true;
            }
            return opponentHasBlocking;
        }

        return false;
    }
}