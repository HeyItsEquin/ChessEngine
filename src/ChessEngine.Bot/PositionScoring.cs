using ChessEngine.Core;

namespace ChessEngine.Bot;

internal enum MoveCategory
{
    Quiet = 0,
    Check = 1,
    Promotion = 2,
    Capture = 3,
    CapturePromotion = 4
}

internal readonly record struct MoveScore(int Priority, int Value)
{
    public int CompareTo(MoveScore other)
    {
        var byPriority = other.Priority.CompareTo(Priority);
        return byPriority != 0 ? byPriority : other.Value.CompareTo(Value);
    }
}

internal static class PositionScoring
{
    private static float GetPieceScore(PieceType t) => t switch
    {
        PieceType.None => 0,
        PieceType.Pawn => 1,
        PieceType.Knight => 3,
        PieceType.Bishop => 3,
        PieceType.Rook => 5,
        PieceType.Queen => 9,
        PieceType.King => 100,
        _ => throw new ArgumentOutOfRangeException(t.ToString())
    };

    internal static float GetPieceAdvantage(Board b, PieceColor c)
    {
        var other = 0f;
        var our = 0f;
        
        foreach (var (_,piece) in b.EnumerateBoard())
        {
            if (piece.Color == c)
                our += GetPieceScore(piece.Type);
            else
                other += GetPieceScore(piece.Type);
        }

        return our-other;
    }
    
    internal static float Evaluate(Game g, PieceColor c)
    {
        var score = GetPieceAdvantage(g.Board,c);
        return score;
    }
    
    internal static bool IsTerminalState(Game g)
    {
        // ? Removed for performance reasons during testing

        if (g.IsCheckmate())
            return true;
        // if (DrawChecker.IsDraw(g) is not DrawType.None)
        //     return true;
        // if (DrawChecker.ClaimableDraw(g) is not null)
        //     return true;
        return false;
    }
    
    private static int VictimScore(PieceType type) => type switch
    {
        PieceType.Pawn => 1,
        PieceType.Knight => 3,
        PieceType.Bishop => 3,
        PieceType.Rook => 5,
        PieceType.Queen => 9,
        _ => 0
    };
    
    private static int AttackerScore(PieceType type) => type switch
    {
        PieceType.Pawn => 1,
        PieceType.Knight => 3,
        PieceType.Bishop => 3,
        PieceType.Rook => 5,
        PieceType.Queen => 9,
        PieceType.King => 100,
        _ => 0
    };

    private static MoveScore ScoreMove(MoveInfo mi)
    {
        var promoted = mi.Type == MoveType.Promotion ? VictimScore(mi.PromotionType) : 0;
        var victim = mi.CapturedType != PieceType.None ? VictimScore(mi.CapturedType) : 0;

        if (promoted > 0 && victim > 0)
            return new MoveScore((int)MoveCategory.CapturePromotion, promoted + victim);
        
        if (victim > 0)
            return new MoveScore((int)MoveCategory.Capture, MvvLva(mi));

        if (promoted > 0)
            return new MoveScore((int)MoveCategory.Promotion, promoted);
        
        if (mi.GivesCheck)
            return new MoveScore((int)MoveCategory.Check,promoted);

        return new MoveScore((int)MoveCategory.Quiet, 0);
    }
    
    private static int MvvLva(MoveInfo mi)
        => 10 * VictimScore(mi.CapturedType) - AttackerScore(mi.PieceType);

    internal static List<MoveInfo> SortLegalMoves(List<MoveInfo> legal)
    {
        if (legal.Count <= 1) return [.. legal];
        
        var scored = new List<(MoveScore Score, int Index, MoveInfo Move)>(legal.Count);
        for (var i = 0; i < legal.Count; i++)
            scored.Add((ScoreMove(legal[i]),i,legal[i]));

        scored.Sort((a,b) =>
        {
            var c = a.Score.CompareTo(b.Score);
            return c != 0 ? c : a.Index.CompareTo(b.Index);
        });
        
        var result = new List<MoveInfo>(legal.Count);
        foreach (var s in scored) result.Add(s.Move);
        return result;
    }
}