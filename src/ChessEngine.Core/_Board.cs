namespace ChessEngine.Core;

internal sealed class _Board
{
    private readonly CacheSlot<LegalMoveTable> _legalMoves;

    internal _Board()
    {
        _legalMoves = new CacheSlot<LegalMoveTable>(() => Version, BuildLegalMoves);
        moveHistory = [];
    }

    internal _BoardState State = new();

    internal LegalMoveTable LegalMoves => _legalMoves.Get();

    internal long Version { get; private set; }
    private void Touch() => Version++;
    
    private Stack<(MoveInfo Move, UndoInfo Info)> moveHistory = [];

    internal void ApplyMove(MoveInfo m)
    {
        AddToHistory(m);
        Touch();
        
        State.HalfMoveClock++;
        if (m.CapturedType != PieceType.None || m.PieceType == PieceType.Pawn)
            State.HalfMoveClock = 0;
        
        if (m.CaptureSquare is Position cs && m.CapturedType != PieceType.None)
            ClearSquare(cs);
        
        ClearSquare(m.From);
        SetSquare(m.To,m.Piece);
        
        if (m.Type == MoveType.Promotion && m.PromotionType != PieceType.None)
            SetSquare(m.To,new(m.PromotionType,m.PieceColor));
        
        if (m.Type == MoveType.CastleKingSide)
        {
            var rook = State.Get(new Position(8,m.From.y).ToIndex());
            ClearSquare(new Position(8,m.From.y));
            SetSquare(new Position(6,m.From.y), rook);
        }
        else if (m.Type == MoveType.CastleQueenSide)
        {
            var rook = State.Get(new Position(1,m.From.y).ToIndex());
            ClearSquare(new Position(1,m.From.y));
            SetSquare(new Position(4,m.From.y),rook);
        }
        
        State.EnPassant = null;
        if (m.Type == MoveType.DoublePawnPush)
            State.EnPassant = new Position(m.From.x,(m.From.y+m.To.y)/2);

        State.Castling = State.Castling.Clear(m);
        
        if (State.SideToMove == PieceColor.Black)
            State.FullMoveNumber++;
        State.SideToMove = State.SideToMove.Other();
    }

    private void AddToHistory(MoveInfo mi)
        => moveHistory.Push((mi,UndoInfo.FromState(State)));

    private void ClearSquare(Position p) => State.Placement[p.ToIndex()] = 0;
    private void SetSquare(Position pos, Piece p) => State.Placement[pos.ToIndex()] = Piece.Encode(p);

    private LegalMoveTable BuildLegalMoves()
        => new(MoveGeneration.GenerateLegalMoves(this));
    
    private void ReverseMove(MoveInfo mi, UndoInfo info)
    {
        SetSquare(mi.From,mi.Piece);
        SetSquare(mi.To,Piece.None);
        
        if (mi.CaptureSquare is Position cap)
            SetSquare(cap,mi.CapturedPiece);
        
        if (mi.Type == MoveType.CastleKingSide)
        {
            SetSquare(new(6,mi.PieceColor.HomeRank(PieceType.Rook)),Piece.None);
            SetSquare(new(8,mi.PieceColor.HomeRank(PieceType.Rook)),new(PieceType.Rook,mi.PieceColor));
        }
        if (mi.Type == MoveType.CastleQueenSide)
        {
            SetSquare(new(4,mi.PieceColor.HomeRank(PieceType.Rook)),Piece.None);
            SetSquare(new(1,mi.PieceColor.HomeRank(PieceType.Rook)),new(PieceType.Rook,mi.PieceColor));
        }
        
        State.SideToMove = info.SideToMove;
        State.EnPassant = info.EnPassantTarget;
        State.Castling = info.Castling;
        State.HalfMoveClock = info.HalfMoveClock;
        State.FullMoveNumber = info.FullMoveNumber;
        
        Touch();
    }

    internal void UndoLastMove()
    {
        var m = moveHistory.Pop();
        ReverseMove(m.Move,m.Info);
    }
}