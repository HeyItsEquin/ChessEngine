using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

internal class Board
{
    private Piece?[] field = new Piece[64];
    
    private string? lastInvalidReason;
    
    public PieceColor SideToMove { get; internal set; } = PieceColor.White;
    public Position? EnPassantTarget { get; set; }
    public bool WhiteKingSideCastle { get; set; } = true;
    public bool WhiteQueenSideCastle { get; set; } = true;
    public bool BlackKingSideCastle { get; set; } = true;
    public bool BlackQueenSideCastle { get; set; } = true;
    
    public int HalfMoves { get; internal set; } = 0;
    public int Moves { get; internal set; } = 1;
    
    public bool Initialized { get; internal set; } = false;

    public override string ToString()
    {
        var str = "";

        for (var y = 8; y >= 1; y--)
        {
            for (var x = 1; x <= 8; x++)
            {
                var pos = new Position(x,y);
                var piece = PieceAt(pos);

                str += piece is null ? "-" : piece.FenIndicator;
                str += " ";
            }
            str += "\n";
        }
        
        return str.Trim();
    }

    public void InitBoard()
    {
        var b = FEN.Parse("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
        field = b.field;
        SideToMove = b.SideToMove;
        EnPassantTarget = b.EnPassantTarget;
        WhiteKingSideCastle = b.WhiteKingSideCastle;
        WhiteQueenSideCastle = b.WhiteQueenSideCastle;
        BlackKingSideCastle = b.BlackKingSideCastle;
        BlackQueenSideCastle = b.BlackQueenSideCastle;
        HalfMoves = b.HalfMoves;
        Moves = b.Moves;
        Initialized = true;
    }
    
    internal void SetField(Piece?[] field)
    {
        if (field.Length != 64) return;
        this.field = field;
    }

    // Roughly "equal", same move, different data :P
    public Move? FindLegalMove(Move m, PieceColor forWhom)
    {
        var uci = m.UCI();
        Move? equal = null;
        foreach (var legal in MoveGeneration.GenerateLegalMoves(this, forWhom))
            if (legal.UCI() == uci)
                equal = legal;
        if (equal is not null)
            return equal;
        else
            lastInvalidReason = WhyInvalid(m,forWhom);
        return null;
    }

    private string? WhyInvalid(Move m, PieceColor forWhom)
    {
        var legal = MoveGeneration.GenerateLegalMoves(this, forWhom);
        
        // Check if usr just forgot to declare a promotion
        var mUci = m.UCI();
        var exists = legal.Any((move) => mUci.StartsWith(move.UCI()[..4], StringComparison.OrdinalIgnoreCase));
        if (exists)
            return $"[{mUci}]: Pawn moved to end rank without declaring a promotion (did you mean to add a q?)";

        return null;
    }

    public string? GetLastInvalidReason() => lastInvalidReason;

    private Move? ResolveForApply(Move m)
    {
        if (m.Piece is not null) return m;

        var legal = MoveGeneration.GenerateLegalMoves(this,SideToMove);
        foreach (var lm in legal)
            if (lm.UCI() == m.UCI()) return lm;
        return null;
    }

    internal void ApplyMove(Move m)
    {
        var resolved = ResolveForApply(m);
        if (resolved is null)
            throw new InvalidOperationException($"Cannot apply move '{m.UCI()}': it is not a legal move for {SideToMove}");
        m = resolved.Value;

        HalfMoves++;
        if (m.IsCapture || m.Piece?.Type == PieceType.Pawn)
            HalfMoves = 0;

        if (m.CaptureSquare is Position cs && m.Captured is not null)
            SetPieceAt(cs, null);

        SetPieceAt(m.From, null);
        SetPieceAt(m.To, m.Piece);

        if (m.Type == MoveType.Promotion && m.Promotion is not null)
        {
            SetPieceAt(m.To, CreatePiece((PieceType)m.Promotion, m.Piece!.Color));
        }

        if (m.Type == MoveType.CastleKingSide)
        {
            var rook = PieceAt(new Position(8, m.From.y));
            SetPieceAt(new Position(8, m.From.y), null);
            SetPieceAt(new Position(6, m.From.y), rook);
        }
        else if (m.Type == MoveType.CastleQueenSide)
        {
            var rook = PieceAt(new Position(1, m.From.y));
            SetPieceAt(new Position(1, m.From.y), null);
            SetPieceAt(new Position(4, m.From.y), rook);
        }
        
        EnPassantTarget = m.Type == MoveType.DoublePawnPush
            ? new Position(m.From.x, (m.From.y + m.To.y)/2) : null;
        
        if (m.Piece is King k)
        {
            if (k.Color == PieceColor.White)
            {
                WhiteKingSideCastle = false;
                WhiteQueenSideCastle = false;
            }
            if (k.Color == PieceColor.Black)
            {
                BlackKingSideCastle = false;
                BlackQueenSideCastle = false;
            }
        }
        if (m.Piece is Rook r) ClearCastleRight(r.Color, m.From);
        if (m.Captured is Rook captured && m.CaptureSquare is Position cap) ClearCastleRight(captured.Color, cap);

        if (SideToMove == PieceColor.Black)
            Moves++;
        SideToMove = SideToMove == PieceColor.White ? PieceColor.Black : PieceColor.White;
    }
    
    public void ApplyMoveUCI(string uci)
    {
        Move m;
        
        try
        {
            m = Move.FromUCI(uci);
        } catch (UCIParseException) { throw; }

        var legal = FindLegalMove(m, SideToMove) ?? throw new UCIParseException(uci);
        ApplyMove(legal);
    }

    public bool TryApplyMove(Move move, out string? failReason)
    {
        failReason = null;
        var legal = FindLegalMove(move,SideToMove);
        if (legal is null)
        {
            failReason = lastInvalidReason;
            return false;
        }
        ApplyMove((Move)legal);
        return true;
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

    public IEnumerable<Position> PiecesRemaining(PieceColor color)
    {
        for (int y = 1; y <= 8; y++)
        for (int x = 1; x <= 8; x++)
        {
            var pos = new Position(x,y);
            if (PieceAt(pos) is Piece p && p.Color == color)
                yield return pos;
        }
    }

    public Piece? PieceAt(Position p) => p.IsOnBoard ? field[p.ToIndex()] : null;
    public void SetPieceAt(Position p, Piece? piece)
    {
        if (p.IsOnBoard) field[p.ToIndex()] = piece;
    }

    public bool IsEmpty(Position p) => p.IsOnBoard && PieceAt(p) is null;

    public Position? FindKing(PieceColor c)
    {
        for (int i = 0; i < 64; i++)
            if (field[i] is King k && k.Color == c)
                return Position.FromIndex(i);
        return null;
    }

    public Board Clone()
    {
        return new Board
        {
            field = (Piece?[])field.Clone(),
            SideToMove = SideToMove,
            EnPassantTarget = EnPassantTarget,
            WhiteKingSideCastle = WhiteKingSideCastle,
            WhiteQueenSideCastle = WhiteQueenSideCastle,
            BlackKingSideCastle = BlackKingSideCastle,
            BlackQueenSideCastle = BlackQueenSideCastle,
            Initialized = Initialized,
            HalfMoves = HalfMoves,
            Moves = Moves
        };
    }

    private static Piece CreatePiece(PieceType t, PieceColor c) => t switch
    {
        PieceType.Pawn => new Pawn(c),
        PieceType.Knight => new Knight(c),
        PieceType.Bishop => new Bishop(c),
        PieceType.Rook => new Rook(c),
        PieceType.Queen => new Queen(c),
        PieceType.King => new King(c),
        _ => throw new ArgumentOutOfRangeException(nameof(t))
    };
    
    public IEnumerable<Piece?> GetRank(int rank)
    {
        if (!new Position(1,rank).IsOnBoard) yield break;
        for (var x = 1; x <= 8; x++)
        {
            var pos = new Position(x,rank);
            yield return PieceAt(pos);
        }
    }
}