namespace ChessEngine.Core;

internal readonly record struct BoardState
{
    public PieceColor SideToMove { get; init; }
    public Position? EnPassantTarget { get; init; }
    public bool WhiteKingSideCastle { get; init; }
    public bool WhiteQueenSideCastle { get; init; }
    public bool BlackKingSideCastle { get; init; }
    public bool BlackQueenSideCastle { get; init; }
    public int HalfMoves { get; init; }
    public int Moves{ get; init; }
}

internal class Board
{
    private Piece[] field = new Piece[64];
    
    public PieceColor SideToMove { get; internal set; } = PieceColor.White;
    public Position? EnPassantTarget { get; internal set; }
    public bool WhiteKingSideCastle { get; internal set; } = true;
    public bool WhiteQueenSideCastle { get; internal set; } = true;
    public bool BlackKingSideCastle { get; internal set; } = true;
    public bool BlackQueenSideCastle { get; internal set; } = true;
    
    public int HalfMoves { get; internal set; } = 0;
    public int Moves { get; internal set; } = 1;
    
    public bool Initialized { get; internal set; } = false;
    
    internal List<MoveInfo> LegalMoveCacheWhite = [];
    internal List<MoveInfo> LegalMoveCacheBlack = [];
    internal bool LegalMoveCacheWhiteDirty = true;
    internal bool LegalMoveCacheBlackDirty = true;
    
    internal List<MoveInfo> MoveHistory => moveHistory.ToList().ConvertAll((el) => el.Move);
    private Stack<(MoveInfo Move, BoardState State)> moveHistory = [];

    public override string ToString()
    {
        var str = "";

        for (var y = 8; y >= 1; y--)
        {
            for (var x = 1; x <= 8; x++)
            {
                var pos = new Position(x,y);
                var piece = PieceAt(pos);

                str += piece.IsNone ? "-" : piece.FenIndicator;
                str += " ";
            }
            str += "\n";
        }
        
        return str.Trim();
    }

    internal void InitBoard()
    {
        var b = Fen.Parse("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
        field = b.field;
        SideToMove = b.SideToMove;
        EnPassantTarget = b.EnPassantTarget;
        WhiteKingSideCastle = b.WhiteKingSideCastle;
        WhiteQueenSideCastle = b.WhiteQueenSideCastle;
        BlackKingSideCastle = b.BlackKingSideCastle;
        BlackQueenSideCastle = b.BlackQueenSideCastle;
        HalfMoves = b.HalfMoves;
        Moves = b.Moves;
        moveHistory = [];
        Initialized = true;
    }
    
    internal void SetField(Piece[] field)
    {
        if (field.Length != 64) return;
        this.field = field;
    }

    private MoveError WhyInvalid(Move m, PieceColor forWhom)
    {
        var legal = MoveGeneration.GenerateLegalMoves(this, forWhom);

        // Check if usr just forgot to declare a promotion
        var exists = legal.Any((move) => m.Uci.StartsWith(move.Move.Uci[..4], StringComparison.OrdinalIgnoreCase));
        if (exists)
            return MoveError.MissingPromotion;
        
        return MoveError.IllegalMove;
    }

    internal void ApplyMove(MoveInfo m)
    {
        AddToHistory(m);

        LegalMoveCacheWhiteDirty = true;
        LegalMoveCacheBlackDirty = true;

        HalfMoves++;
        if (m.CapturedType != PieceType.None || m.PieceType == PieceType.Pawn)
            HalfMoves = 0;

        if (m.CaptureSquare is Position cs && m.CapturedType != PieceType.None)
            SetPieceAt(cs, new(PieceType.None,PieceColor.White));

        SetPieceAt(m.Move.From, new(PieceType.None,PieceColor.White));
        SetPieceAt(m.Move.To, new(m.PieceType,m.PieceColor));

        if (m.Type == MoveType.Promotion && m.PromotionType != PieceType.None)
        {
            SetPieceAt(m.Move.To, CreatePiece(m.PromotionType, m.PieceColor));
        }

        if (m.Type == MoveType.CastleKingSide)
        {
            var rook = PieceAt(new Position(8, m.Move.From.y));
            SetPieceAt(new Position(8, m.Move.From.y), new(PieceType.None,PieceColor.White));
            SetPieceAt(new Position(6, m.Move.From.y), rook);
        }
        else if (m.Type == MoveType.CastleQueenSide)
        {
            var rook = PieceAt(new Position(1, m.Move.From.y));
            SetPieceAt(new Position(1, m.Move.From.y), new(PieceType.None,PieceColor.White));
            SetPieceAt(new Position(4, m.Move.From.y), rook);
        }
        
        EnPassantTarget = null;
        if (m.Type == MoveType.DoublePawnPush)
            EnPassantTarget = new Position(m.From.x, (m.From.y + m.To.y)/2);
        
        if (m.PieceType == PieceType.King)
        {
            if (m.PieceColor == PieceColor.White)
            {
                WhiteKingSideCastle = false;
                WhiteQueenSideCastle = false;
            }
            if (m.PieceColor == PieceColor.Black)
            {
                BlackKingSideCastle = false;
                BlackQueenSideCastle = false;
            }
        }
        if (m.PieceType == PieceType.Rook) ClearCastleRight(m.PieceColor, m.Move.From);
        if (m.CapturedType == PieceType.Rook && m.CaptureSquare is Position cap) ClearCastleRight(m.CaptureColor, cap);

        if (SideToMove == PieceColor.Black)
            Moves++;
        SideToMove = SideToMove == PieceColor.White ? PieceColor.Black : PieceColor.White;
    }
    
    private void AddToHistory(MoveInfo mi)
    {
        var s = new BoardState
        {
            SideToMove = SideToMove,
            EnPassantTarget = EnPassantTarget,
            WhiteKingSideCastle = WhiteKingSideCastle,
            WhiteQueenSideCastle = WhiteQueenSideCastle,
            BlackKingSideCastle = BlackKingSideCastle,
            BlackQueenSideCastle = BlackQueenSideCastle,
            HalfMoves = HalfMoves,
            Moves = Moves
        };
        moveHistory.Push((mi,s));
    }
    
    internal bool TryApplyMove(Move move, out MoveInfo applied, out MoveError failReason)
    {
        var set = MoveResolver.Resolve(this);
        if (!set.TryGet(move.From,move.To,move.Promotion,out applied))
        {
            failReason = WhyInvalid(move,SideToMove);
            return false;
        }

        ApplyMove(applied);
        failReason = MoveError.None;
        return true;
    }

    internal bool HasLegalEnPassantCapture(Position epSquare, PieceColor mover)
    {
        var dy = mover == PieceColor.White ? 1 : -1;
        foreach (var dx in new[] { -1, 1 })
        {
            var pawnSq = new Position(epSquare.x+dx,epSquare.y+dy);
            if (!pawnSq.IsOnBoard) continue;
            var p = PieceAt(pawnSq);
            if (p.Type != PieceType.Pawn || p.Color != mover.Other()) continue;

            var victimSq = new Position(epSquare.x,epSquare.y+dy);
            if (!victimSq.IsOnBoard) continue;

            var copy = Clone();
            copy.SetPieceAt(victimSq,new(PieceType.None,PieceColor.White));
            copy.SetPieceAt(pawnSq,new(PieceType.None,PieceColor.White));
            copy.SetPieceAt(epSquare,new(PieceType.Pawn,mover.Other()));

            var king = copy.FindKing(mover.Other());
            if (king is null) continue;
            if (!MoveGeneration.IsSquareAttacked(copy,king.Value,mover))
                return true;
        }
        return false;
    }

    private void ClearCastleRight(PieceColor color, Position square)
    {
        if (color == PieceColor.White)
        {
            if (square == new Position(8,1)) WhiteKingSideCastle = false;
            if (square == new Position(1,1)) WhiteQueenSideCastle = false;
        }
        else
        {
            if (square == new Position(8,8)) BlackKingSideCastle = false;
            if (square == new Position(1,8)) BlackQueenSideCastle = false;
        }
    }

    internal IEnumerable<Position> PiecesRemaining(PieceColor color)
    {
        for (int y = 1; y <= 8; y++)
        for (int x = 1; x <= 8; x++)
        {
            var pos = new Position(x,y);
            if (PieceAt(pos).Type != PieceType.None && PieceAt(pos).Color == color)
                yield return pos;
        }
    }

    internal Piece PieceAt(Position p) => p.IsOnBoard ? field[p.ToIndex()] : new(PieceType.None,PieceColor.White);
    internal void SetPieceAt(Position p, Piece piece)
    {
        LegalMoveCacheWhiteDirty = true;
        LegalMoveCacheBlackDirty = true;
        if (p.IsOnBoard) field[p.ToIndex()] = piece;
    }

    internal bool IsEmpty(Position p) => p.IsOnBoard && PieceAt(p).IsNone;

    internal Position? FindKing(PieceColor c)
    {
        for (int i = 0; i < 64; i++)
            if (field[i].Type == PieceType.King && field[i].Color == c)
                return Position.FromIndex(i);
        return null;
    }

    internal Board Clone()
    {
        return new Board
        {
            field = (Piece[])field.Clone(),
            SideToMove = SideToMove,
            EnPassantTarget = EnPassantTarget,
            WhiteKingSideCastle = WhiteKingSideCastle,
            WhiteQueenSideCastle = WhiteQueenSideCastle,
            BlackKingSideCastle = BlackKingSideCastle,
            BlackQueenSideCastle = BlackQueenSideCastle,
            Initialized = Initialized,
            HalfMoves = HalfMoves,
            Moves = Moves,
            LegalMoveCacheWhite = [],
            LegalMoveCacheWhiteDirty = true,
            LegalMoveCacheBlack = [],
            LegalMoveCacheBlackDirty = true,
        };
    }

    private static Piece CreatePiece(PieceType t, PieceColor c)
        => new(t,c);
    
    internal IEnumerable<Piece> GetRank(int rank)
    {
        if (!new Position(1,rank).IsOnBoard) yield break;
        for (var x = 1; x <= 8; x++)
        {
            var pos = new Position(x,rank);
            yield return PieceAt(pos);
        }
    }
    
    internal IEnumerable<(Position Position, Piece Piece)> EnumerateBoard()
    {
        for (int y = 1; y <= 8; y++)
        for (int x = 1; x <= 8; x++)
            yield return (new(x,y), PieceAt(new(x,y)));
    }
    
    // NEVER CALL THIS SHIT IF IT AIN'T ACTUALLY THE LAST MOVE
    private void ReverseMove(MoveInfo mi, BoardState state)
    {
        // TODO: Add proper validation to this
        SetPieceAt(mi.From,mi.Piece);
        SetPieceAt(mi.To,Piece.None);
        
        if (mi.CaptureSquare is Position cap)
            SetPieceAt(cap,mi.CapturedPiece);
        
        if (mi.Type == MoveType.CastleKingSide)
        {
            SetPieceAt(new(6,mi.PieceColor.HomeRank(PieceType.Rook)),Piece.None);
            SetPieceAt(new(8,mi.PieceColor.HomeRank(PieceType.Rook)),new(PieceType.Rook,mi.PieceColor));
        }
        if (mi.Type == MoveType.CastleQueenSide)
        {
            SetPieceAt(new(4,mi.PieceColor.HomeRank(PieceType.Rook)),Piece.None);
            SetPieceAt(new(1,mi.PieceColor.HomeRank(PieceType.Rook)),new(PieceType.Rook,mi.PieceColor));
        }
        
        SideToMove = state.SideToMove;
        EnPassantTarget = state.EnPassantTarget;
        WhiteKingSideCastle = state.WhiteKingSideCastle;
        WhiteQueenSideCastle = state.WhiteQueenSideCastle;
        BlackKingSideCastle = state.BlackKingSideCastle;
        BlackQueenSideCastle = state.BlackQueenSideCastle;
        HalfMoves = state.HalfMoves;
        Moves = state.Moves;
        
        LegalMoveCacheWhiteDirty = true;
        LegalMoveCacheBlackDirty = true;
    }

    internal void UndoLastMove()
    {
        var m = moveHistory.Pop();
        ReverseMove(m.Move,m.State);
    }
}