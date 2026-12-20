using ChessEngine.Core;

namespace ChessEngine.Bot;

internal static class PositionScoring
{
    private static float GetPieceScore(PieceType t) => t switch
    {
        PieceType.Pawn => 1,
        PieceType.Knight => 3,
        PieceType.Bishop => 3,
        PieceType.Rook => 5,
        PieceType.Queen => 9,
        _ => -1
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

        // if (g.IsCheckmate())
        //     return true;
        // if (DrawChecker.IsDraw(g) is not DrawType.None)
        //     return true;
        // if (DrawChecker.ClaimableDraw(g) is not null)
        //     return true;
        return false;
    }
}