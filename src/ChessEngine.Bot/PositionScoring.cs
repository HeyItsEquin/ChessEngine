using System.Reflection.Metadata.Ecma335;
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
    private static int[] PawnPositionTableMg = [
          0,   0,   0,   0,   0,   0,  0,   0,
         98, 134,  61,  95,  68, 126, 34, -11,
         -6,   7,  26,  31,  65,  56, 25, -20,
        -14,  13,   6,  21,  23,  12, 17, -23,
        -27,  -2,  -5,  12,  17,   6, 10, -25,
        -26,  -4,  -4, -10,   3,   3, 33, -12,
        -35,  -1, -20, -23, -15,  24, 38, -22,
          0,   0,   0,   0,   0,   0,  0,   0,
    ];
    
    private static int[] KnightPositionTableMg = [
        -167, -89, -34, -49,  61, -97, -15, -107,
         -73, -41,  72,  36,  23,  62,   7,  -17,
         -47,  60,  37,  65,  84, 129,  73,   44,
          -9,  17,  19,  53,  37,  69,  18,   22,
         -13,   4,  16,  13,  28,  19,  21,   -8,
         -23,  -9,  12,  10,  19,  17,  25,  -16,
         -29, -53, -12,  -3,  -1,  18, -14,  -19,
        -105, -21, -58, -33, -17, -28, -19,  -23,
    ];
    
    private static int[] BishopPositionTableMg = [
        -29,   4, -82, -37, -25, -42,   7,  -8,
        -26,  16, -18, -13,  30,  59,  18, -47,
        -16,  37,  43,  40,  35,  50,  37,  -2,
         -4,   5,  19,  50,  37,  37,   7,  -2,
         -6,  13,  13,  26,  34,  12,  10,   4,
          0,  15,  15,  15,  14,  27,  18,  10,
          4,  15,  16,   0,   7,  21,  33,   1,
        -33,  -3, -14, -21, -13, -12, -39, -21,
    ];
    
    private static int[] RookPositionTableMg = [
         32,  42,  32,  51, 63,  9,  31,  43,
         27,  32,  58,  62, 80, 67,  26,  44,
         -5,  19,  26,  36, 17, 45,  61,  16,
        -24, -11,   7,  26, 24, 35,  -8, -20,
        -36, -26, -12,  -1,  9, -7,   6, -23,
        -45, -25, -16, -17,  3,  0,  -5, -33,
        -44, -16, -20,  -9, -1, 11,  -6, -71,
        -19, -13,   1,  17, 16,  7, -37, -26,
    ];
    
    private static int[] QueenPositionTableMg = [
        -28,   0,  29,  12,  59,  44,  43,  45,
        -24, -39,  -5,   1, -16,  57,  28,  54,
        -13, -17,   7,   8,  29,  56,  47,  57,
        -27, -27, -16, -16,  -1,  17,  -2,   1,
         -9, -26,  -9, -10,  -2,  -4,   3,  -3,
        -14,   2, -11,  -2,  -5,   2,  14,   5,
        -35,  -8,  11,   2,   8,  15,  -3,   1,
         -1, -18,  -9,  10, -15, -25, -31, -50,
    ];
    
    private static int[] KingPositionTableMg = [
        -65,  23,  16, -15, -56, -34,   2,  13,
         29,  -1, -20,  -7,  -8,  -4, -38, -29,
         -9,  24,   2, -16, -20,   6,  22, -22,
        -17, -20, -12, -27, -30, -25, -14, -36,
        -49,  -1, -27, -39, -46, -44, -33, -51,
        -14, -14, -22, -46, -44, -30, -15, -27,
          1,   7,  -8, -64, -43, -16,   9,   8,
        -15,  36,  12, -54,   8, -28,  24,  14,
    ];
    
    private static int GetPositionBonus(Piece p, Position pos)
    {
        if (p.Type == PieceType.None)
            return 0;
        var table = p.Type switch
        {
            PieceType.Pawn => PawnPositionTableMg,
            PieceType.Knight => KnightPositionTableMg,
            PieceType.Bishop => BishopPositionTableMg,
            PieceType.Rook => RookPositionTableMg,
            PieceType.Queen => QueenPositionTableMg,
            PieceType.King => KingPositionTableMg,
            _ => new int[64]
        };
        
        var i = pos.ToIndex();
        var file = i%8;
        var rank = i/8;

        var row = p.Color == PieceColor.Black ? rank : 7 - rank;
        return table[row*8+file];
    }

    private static int GetPositionBonus(MoveInfo mi)
        => GetPositionBonus(mi.Piece,mi.To);

    private static float GetPositionScore(Board b, PieceColor c)
    {
        var score = 0f;

        foreach (var (pos,piece) in b.EnumerateBoard())
        {
            var bonus = GetPositionBonus(piece,pos);
            score += piece.Color == c ? bonus : -bonus;
        }
        
        return score;
    }

    private static float GetPieceScore(PieceType t) => t switch
    {
        PieceType.None => 0,
        PieceType.Pawn => 100,
        PieceType.Knight => 320,
        PieceType.Bishop => 330,
        PieceType.Rook => 500,
        PieceType.Queen => 900,
        PieceType.King => 10000,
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
        var score = GetPositionScore(g.Board,c) + GetPieceAdvantage(g.Board,c);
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
        PieceType.Pawn => 100,
        PieceType.Knight => 320,
        PieceType.Bishop => 330,
        PieceType.Rook => 500,
        PieceType.Queen => 900,
        _ => 0
    };
    
    private static int AttackerScore(PieceType type) => type switch
    {
        PieceType.Pawn => 100,
        PieceType.Knight => 320,
        PieceType.Bishop => 330,
        PieceType.Rook => 500,
        PieceType.Queen => 900,
        PieceType.King => 10000,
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

        var delta = GetPositionBonus(mi.Piece,mi.To) - GetPositionBonus(mi.Piece,mi.From);

        return new MoveScore((int)MoveCategory.Quiet, delta);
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