namespace ChessEngine.Core;

[Flags] enum CastlingRights { None,WK,WQ,BK,BQ }

internal static class CastlingRightsExtensions
{
    internal static CastlingRights Clear(this CastlingRights rights, MoveInfo move)
    {
        var flags = rights;
        if (move.PieceType == PieceType.King)
        {
            if (move.PieceColor == PieceColor.White)
            {
                flags &= ~CastlingRights.WK;
                flags &= ~CastlingRights.WQ;
            }
            else
            {
                flags &= ~CastlingRights.BK;
                flags &= ~CastlingRights.BQ;
            }
        }
        
        if (move.PieceType == PieceType.Rook)
        {
            if (move.PieceColor == PieceColor.White)
            {
                if (move.From == new Position(8,1)) flags &= ~CastlingRights.WK;
                if (move.From == new Position(1,1)) flags &= ~CastlingRights.WQ;
            }
            else
            {
                if (move.From == new Position(8,8)) flags &= ~CastlingRights.BK;
                if (move.From == new Position(1,8)) flags &= ~CastlingRights.BQ;
            }
        }
        if (move.CapturedType == PieceType.Rook && move.CaptureSquare is Position cap)
        {
            if (move.CaptureColor == PieceColor.White)
            {
                if (cap == new Position(8,1)) flags &= ~CastlingRights.WK;
                if (cap == new Position(1,1)) flags &= ~CastlingRights.WQ;
            }
            else
            {
                if (cap == new Position(8,8)) flags &= ~CastlingRights.BK;
                if (cap == new Position(1,8)) flags &= ~CastlingRights.BQ;
            }
        }
        return flags;
    }
}

internal record struct _BoardState
{
    internal readonly static int[] DefaultPlacement = [
        4,2,3,5,6,3,2,4,
        1,1,1,1,1,1,1,1,
        0,0,0,0,0,0,0,0,
        0,0,0,0,0,0,0,0,
        0,0,0,0,0,0,0,0,
        0,0,0,0,0,0,0,0,
        -1,-1,-1,-1,-1,-1,-1,-1,
        -4,-2,-3,-5,-6,-3,-2,-4
    ];
    
    public _BoardState()
    {
        Placement = (int[])DefaultPlacement.Clone();
        SideToMove = PieceColor.White;
        Castling = CastlingRights.WK | CastlingRights.WQ | CastlingRights.BK | CastlingRights.BQ;
        EnPassant = null;
        HalfMoveClock = 0;
        FullMoveNumber = 0;
        Zobrist = 0;
    }

    internal readonly Piece Get(int idx) => Piece.Decode(Placement[idx]);
    internal readonly Piece Get(Position p) => Get(p.ToIndex());
    
    internal readonly bool IsEmpty(Position p) => Get(p) == 0;

    internal readonly Position? FindKing(PieceColor color)
    {
        for(int i = 0; i < 64; i++)
        {
            var piece = Get(i);
            if (piece.Type == PieceType.King && piece.Color == color)
                return Position.FromIndex(i);
        }
        return null;
    }

    internal int[] Placement { get; set; }
    internal PieceColor SideToMove { get; set; }
    internal CastlingRights Castling { get; set; }
    internal Position? EnPassant { get; set; }
    internal int HalfMoveClock { get; set; }
    internal int FullMoveNumber { get; set; }
    internal ulong Zobrist { get; set; } // TODO: Implement zobrist hash
}