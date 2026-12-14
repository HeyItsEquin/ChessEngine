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
        
        if (b.HalfMoves >= 150 && MoveGeneration.GenerateLegalMoves(b,b.SideToMove).Any()) return DrawType.SeventyFiveMoveRule;
        if (IsFivefoldRepitition(g)) return DrawType.FivefoldRepitition;

        return DrawType.None;
    }
    
    public static ClaimableDrawType? ClaimableDraw(Game g)
    {
        if (!g.InGame || !g.Board.Initialized) return null;
        var b = g.Board;

        if (b.HalfMoves >= 100 && MoveGeneration.GenerateLegalMoves(b,b.SideToMove).Any()) return ClaimableDrawType.FiftyMoveRule;
        if (CanReachFiftyMoveRule(g)) return ClaimableDrawType.FiftyMoveRule;
        if (IsThreefoldRepitition(g)) return ClaimableDrawType.ThreefoldRepetition;

        return null;
    }
    
    private static bool CanReachFiftyMoveRule(Game g)
    {
        var b = g.Board;
        if (b.HalfMoves != 99) return false;

        foreach (var mv in MoveGeneration.GenerateLegalMoves(b,b.SideToMove))
        {
            if (mv.PieceType == PieceType.Pawn || mv.CapturedType != PieceType.None) continue;

            var copy = b.Clone();
            copy.ApplyMove(mv);
            if (MoveGeneration.GenerateLegalMoves(copy,copy.SideToMove).Any())
                return true;
        }
        return false;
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
        foreach (var pos in b.PiecesRemaining(color))
        {
            var t = b.PieceAt(pos).Type;
            if (t is PieceType.Pawn or PieceType.Rook or PieceType.Queen) return true;
        }

        int myKnights = 0, myBishops = 0;
        foreach (var pos in b.PiecesRemaining(color))
        {
            var t = b.PieceAt(pos).Type;
            if (t == PieceType.Knight) myKnights++;
            if (t == PieceType.Bishop) myBishops++;
        }
        
        bool opponentHasSupport = false;
        foreach (var pos in b.PiecesRemaining(color.Other()))
        {
            var t = b.PieceAt(pos).Type;
            if (t is PieceType.Pawn or PieceType.Knight or PieceType.Bishop or PieceType.Rook)
                opponentHasSupport = true;
        }

        if (myKnights > 0)
        {
            int myPieces = b.PiecesRemaining(color).Count();
            return !(myPieces <= 2 && !opponentHasSupport);
        }

        if (myBishops > 0)
        {
            bool anyLight = false, anyDark = false, anyPawn = false, anyKnight = false;
            foreach (var c in new[] { PieceColor.White, PieceColor.Black })
            {
                foreach (var pos in b.PiecesRemaining(c))
                {
                    var t = b.PieceAt(pos).Type;
                    if (t == PieceType.Bishop)
                    {
                        if (pos.IsLightSquare()) anyLight = true;
                        else anyDark = true;
                    }
                    if (t == PieceType.Pawn) anyPawn = true;
                    if (t == PieceType.Knight) anyKnight = true;
                }
            }
            bool allBishopsSameColor = !(anyLight && anyDark);
            return !(allBishopsSameColor && !anyPawn && !anyKnight);
        }

        return false;
    }
}