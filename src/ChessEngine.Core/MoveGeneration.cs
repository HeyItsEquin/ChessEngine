using System.Runtime.InteropServices;

namespace ChessEngine.Core;

internal class MoveGeneration
{
    public static readonly (int dx, int dy)[] SliderStraightOffsets = [ (-1,0),(1,0),(0,1),(0,-1) ];
    public static readonly (int dx, int dy)[] SliderDiagonalOffsets = [ (-1,1),(1,1),(1,-1),(-1,-1) ];
    public static readonly (int dx, int dy)[] KnightMoveOffsets = [ (-2,1),(-1,2),(1,2),(2,1),(-2,-1),(-1,-2),(1,-2),(2,-1) ];
    public static readonly (int dx, int dy)[] KingMoveOffsets = [ (-1,1),(0,1),(1,1),(1,0),(1,-1),(0,-1),(-1,-1),(-1,0) ];
    
    private static List<MoveInfo> GeneratePseudoLegalMoves(_BoardState board)
    {
        var moves = new List<MoveInfo>();
        
        for(int y = 1; y <= 8; y++)
        for(int x = 1; x <= 8; x++)
        {
            var from = new Position(x,y);
            var piece = board.Get(from.ToIndex());
            if (piece == 0) continue;
            
            switch(piece.Type)
            {
                case PieceType.Pawn:
                    AddPawnMoves(board,moves,from,piece);
                    break;
                case PieceType.Knight:
                    AddKnightMoves(board,moves,from,piece);
                    break;
                case PieceType.Bishop:
                    AddSliderMoves(board,moves,from,piece,SliderDiagonalOffsets);
                    break;
                case PieceType.Rook:
                    AddSliderMoves(board,moves,from,piece,SliderStraightOffsets);
                    break;
                case PieceType.Queen:
                    AddSliderMoves(board,moves,from,piece,SliderDiagonalOffsets.Concat(SliderStraightOffsets).ToArray());
                    break;
                case PieceType.King:
                    AddKingMoves(board,moves,from,piece);
                    AddCastleMoves(board,moves,from,piece);
                    break;
            }
        }
        
        return [.. moves.Where((move) => move.CapturedType != PieceType.King)];
    }

    internal static List<MoveInfo> GenerateLegalMoves(_Board b)
    {
        var legal = new List<MoveInfo>();
        foreach (var move in GeneratePseudoLegalMoves(b.State))
        {
            var preAnnotate = move;

            b.ApplyMove(move);

            var king = b.State.FindKing(move.PieceColor);
            if (king is null) continue;

            var enemyKing = b.State.FindKing(move.PieceColor.Other());
            if (enemyKing is null) continue;

            if (IsSquareAttacked(b.State,enemyKing.Value,move.PieceColor))
                preAnnotate = preAnnotate with { GivesCheck = true };
            
            if (!IsSquareAttacked(b.State,king.Value,move.PieceColor.Other()))
                legal.Add(preAnnotate);

            b.UndoLastMove();
        }
        return legal;
    }

    private static void AddPawnMoves(_BoardState board, List<MoveInfo> moves, Position from, Piece piece)
    {
        var dy = piece.Color == PieceColor.Black ? -1 : 1;
        int startRank = piece.Color.HomeRank(PieceType.Pawn);
        
        var one = from.Offset(0,dy);
        if (board.Get(one.ToIndex()) == 0)
        {
            if (one.y is 8 or 1)
                AddPromotionMoves(moves,from,one,piece,null,null);
            else
                moves.Add(new MoveInfo { Move = new() { From = from, To = one }, PieceType = piece.Type, PieceColor = piece.Color });

            if (from.y == startRank)
            {
                var two = from.Offset(0,dy*2);
                if (board.Get(two.ToIndex()) == 0)
                    moves.Add(new MoveInfo { Move = new() { From = from, To = two }, PieceType = piece.Type, PieceColor = piece.Color, Type = MoveType.DoublePawnPush });
            }
        }
        
        foreach (int dx in new[] {-1, 1})
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = board.Get(to.ToIndex());
            if (target != 0 && target.Color != piece.Color)
            {
                if (to.y is 8 or 1)
                    AddPromotionMoves(moves,from,to,piece,target,to);
                else
                    moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
            }
            else if (target == 0 && board.EnPassant is Position ep && ep == to)
            {
                var victim = board.Get(to.Offset(0,-dy).ToIndex());
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color,
                    CapturedType = victim.Type, CaptureColor = victim.Color, CaptureSquare = to.Offset(0,-dy),
                    Type = MoveType.EnPassant
                });
            }
        }
    }

    private static void AddKnightMoves(_BoardState board, List<MoveInfo> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = board.Get(to.ToIndex());
            if (target == 0)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color });
            else if (target.Color != piece.Color)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
        }
    }

    private static void AddSliderMoves(_BoardState board, List<MoveInfo> moves, Position from, Piece piece, (int,int)[] dirs)
    {
        foreach (var (dx, dy) in dirs)
        {
            var cur = from.Offset(dx,dy);
            while (cur.IsOnBoard)
            {
                var target = board.Get(cur.ToIndex());
                if (target == 0)
                    moves.Add(new MoveInfo { Move = new() { From = from, To = cur }, PieceType = piece.Type, PieceColor = piece.Color });
                else
                {
                    if (target.Color != piece.Color)
                    {
                        moves.Add(new MoveInfo
                        {
                            Move = new() { From = from, To = cur }, PieceColor = piece.Color,
                            PieceType = piece.Type, CapturedType = target.Type, CaptureSquare = cur, CaptureColor = target.Color
                        });
                    }
                    break;
                }

                cur = cur.Offset(dx,dy);
            }
        }
    }

    private static void AddKingMoves(_BoardState board, List<MoveInfo> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = board.Get(to.ToIndex());
            if (target.Type == PieceType.None)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color });
            else if (target.Color != piece.Color)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
        }
    }

    private static void AddCastleMoves(_BoardState board, List<MoveInfo> moves, Position from, Piece piece)
    {
        var homeRank = piece.Color.HomeRank(PieceType.King);
        if (from.x != 5 || from.y != homeRank) return;

        if (IsInCheck(board, piece.Color)) return;

        bool kingSideRight = piece.Color == PieceColor.White ? board.Castling.HasFlag(CastlingRights.WK) : board.Castling.HasFlag(CastlingRights.BK);
        if (kingSideRight)
        {
            var rFrom = new Position(8,homeRank);
            var transit = new Position(6,homeRank);
            var kTo = new Position(7,homeRank);

            if (board.Get(rFrom.ToIndex()).Type == PieceType.Rook
                && board.Get(rFrom.ToIndex()).Color == piece.Color
                && board.Get(transit.ToIndex()) == 0
                && board.Get(kTo.ToIndex()) == 0
                && !IsSquareAttacked(board,transit,piece.Color.Other())
                && !IsSquareAttacked(board,kTo,piece.Color.Other()))
            {
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = kTo },
                    PieceType = piece.Type, PieceColor = piece.Color,
                    Type = MoveType.CastleKingSide
                });
            }
        }
        bool queenSideRight = piece.Color == PieceColor.White ? board.Castling.HasFlag(CastlingRights.WQ) : board.Castling.HasFlag(CastlingRights.BQ);
        if (queenSideRight)
        {
            var rFrom = new Position(1,homeRank);
            var bSquare = new Position(2,homeRank);
            var transit = new Position(4,homeRank);
            var kTo = new Position(3,homeRank);

            if (board.Get(rFrom.ToIndex()).Type == PieceType.Rook
                && board.Get(rFrom.ToIndex()).Color == piece.Color
                && board.Get(bSquare.ToIndex()) == 0
                && board.Get(transit.ToIndex()) == 0
                && board.Get(kTo.ToIndex()) == 0
                && !IsSquareAttacked(board,transit,piece.Color.Other())
                && !IsSquareAttacked(board,kTo,piece.Color.Other()))
            {
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = kTo },
                    PieceType = piece.Type, PieceColor = piece.Color,
                    Type = MoveType.CastleQueenSide
                });
            }
        }
    }

    public static bool IsInCheck(_BoardState board, PieceColor color)
    {
        Position? king = null;
        for (int i = 0; i < 64; i++)
        {
            var piece = board.Get(i);
            if (piece.Type == PieceType.King && piece.Color == color)
                king = Position.FromIndex(i);
        }
        if (king is null) return false;
        return true;
    }

    public static bool IsInCheck(Board b, PieceColor color)
    {
        var king = b.FindKing(color);
        if (king is null) return false;
        var opponent = color == PieceColor.White ? PieceColor.Black : PieceColor.White;
        return IsSquareAttacked(b, (Position)king, opponent);
    }

    public static bool IsStalemate(Board b, PieceColor color)
        => b.FindKing(color) is not null
           && !IsInCheck(b,color)
           && GenerateLegalMoves(b,color).Count == 0;

    public static bool IsCheckmate(Board b, PieceColor color)
        => b.FindKing(color) is not null
           && IsInCheck(b,color)
           && GenerateLegalMoves(b,color).Count == 0;

    public static List<MoveInfo> GenerateLegalMoves(Board b, PieceColor color)
    {
        if (color == PieceColor.White && !b.LegalMoveCacheWhiteDirty)
            return b.LegalMoveCacheWhite;
        if (color == PieceColor.Black && !b.LegalMoveCacheBlackDirty)
            return b.LegalMoveCacheBlack;

        var legal = new List<MoveInfo>();
        foreach (var move in GeneratePseudoLegalMoves(b,color))
        {
            var preAnnotate = move;
            
            b.ApplyMove(move);

            var king = b.FindKing(color);
            if (king is null) continue;

            var enemyKing = b.FindKing(color.Other());
            if (enemyKing is null) continue;

            if (IsSquareAttacked(b,enemyKing.Value,color))
                preAnnotate = preAnnotate with { GivesCheck = true };

            if (!IsSquareAttacked(b, king.Value, color.Other()))
                legal.Add(preAnnotate);
            
            b.UndoLastMove();
        }

        if (color == PieceColor.White)
        {
            b.LegalMoveCacheWhite = legal;
            b.LegalMoveCacheWhiteDirty = false;
        }
        else
        {
            b.LegalMoveCacheBlack = legal;
            b.LegalMoveCacheBlackDirty = false;
        }
        return legal;
    }

    private static List<MoveInfo> GeneratePseudoLegalMoves(Board b, PieceColor c)
    {
        var moves = new List<MoveInfo>();
        
        for(int y = 1; y <= 8; y++)
        for(int x = 1; x <= 8; x++)
        {
            var from = new Position(x,y);
            var piece = b.PieceAt(from);
            if (piece.Type == PieceType.None || piece.Color != c) continue;
            
            switch(piece.Type)
            {
                case PieceType.Pawn:
                    AddPawnMoves(b,moves,from,piece);
                    break;
                case PieceType.Knight:
                    AddKnightMoves(b,moves,from,piece);
                    break;
                case PieceType.Bishop:
                    AddSliderMoves(b,moves,from,piece,SliderDiagonalOffsets);
                    break;
                case PieceType.Rook:
                    AddSliderMoves(b,moves,from,piece,SliderStraightOffsets);
                    break;
                case PieceType.Queen:
                    AddSliderMoves(b,moves,from,piece,SliderDiagonalOffsets.Concat(SliderStraightOffsets).ToArray());
                    break;
                case PieceType.King:
                    AddKingMoves(b,moves,from,piece);
                    AddCastleMoves(b,moves,from,piece);
                    break;
            }
        }
        
        return [.. moves.Where((move) => move.CapturedType != PieceType.King)];
    }

    private static void AddSliderMoves(Board b, List<MoveInfo> moves, Position from, Piece piece, (int,int)[] dirs)
    {
        foreach (var (dx, dy) in dirs)
        {
            var cur = from.Offset(dx, dy);
            while (cur.IsOnBoard)
            {
                var target = b.PieceAt(cur);

                if (target.Type == PieceType.None)
                {
                    moves.Add(new MoveInfo { Move = new() { From = from, To = cur }, PieceType = piece.Type, PieceColor = piece.Color });
                }
                else
                {
                    if (target.Color != piece.Color)
                    {
                        moves.Add(new MoveInfo
                        {
                            Move = new() { From = from, To = cur }, PieceColor = piece.Color,
                            PieceType = piece.Type,
                            CapturedType = target.Type, CaptureSquare = cur, CaptureColor = target.Color
                        });
                    }
                    break;
                }
                
                cur = cur.Offset(dx,dy);
            }
        }
    }

    private static void AddKnightMoves(Board b, List<MoveInfo> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);
            if (target.Type == PieceType.None)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color });
            else if (target.Color != piece.Color)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
        }
    }

    private static void AddKingMoves(Board b, List<MoveInfo> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);
            if (target.Type == PieceType.None)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color });
            else if (target.Color != piece.Color)
                moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
        }
    }

    private static void AddPawnMoves(Board b, List<MoveInfo> moves, Position from, Piece piece)
    {
        int dy = piece.Color == PieceColor.Black ? -1 : 1;
        int startRank = piece.Color == PieceColor.Black ? 7 : 2;

        var one = from.Offset(0,dy);
        if (b.IsEmpty(one))
        {
            if (one.y is 8 or 1)
                AddPromotionMoves(moves,from,one,piece,null,null);
            else
                moves.Add(new MoveInfo { Move = new() { From = from, To = one }, PieceType = piece.Type, PieceColor = piece.Color });
            
            if (from.y == startRank)
            {
                var two = from.Offset(0,dy*2);
                if (b.IsEmpty(two))
                {
                    moves.Add(new MoveInfo { Move = new() { From = from, To = two }, PieceType = piece.Type, PieceColor = piece.Color, Type = MoveType.DoublePawnPush });
                }
            }
        }
        
        foreach (int dx in new[] { -1, 1 })
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);
            if (target.Type != PieceType.None && target.Color != piece.Color)
            {
                if (to.y is 8 or 1)
                    AddPromotionMoves(moves,from,to,piece,target,to);
                else
                    moves.Add(new MoveInfo { Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color, CapturedType = target.Type, CaptureColor = target.Color, CaptureSquare = to });
            }
            else if (target.Type == PieceType.None && b.EnPassantTarget is Position ep && ep == to)
            {
                var victim = b.PieceAt(to.Offset(0,-dy));
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = to }, PieceType = piece.Type, PieceColor = piece.Color,
                    CapturedType = victim.Type, CaptureColor = victim.Color, CaptureSquare = to.Offset(0,-dy),
                    Type = MoveType.EnPassant
                });
            }
        }
    }

    private static void AddPromotionMoves(List<MoveInfo> moves, Position from, Position to, Piece piece, Piece? captured, Position? captureSquare)
    {
        var q = new MoveInfo
        {
            Move = new() { From = from, To = to, Promotion = PieceType.Queen }, PieceColor = piece.Color,
            PieceType = piece.Type, CapturedType = captured?.Type ?? PieceType.None, CaptureColor = captured?.Color ?? PieceColor.White,
            CaptureSquare = captureSquare,
            Type = MoveType.Promotion, PromotionType = PieceType.Queen
        };
        var r = new MoveInfo
        {
            Move = new() { From = from, To = to, Promotion = PieceType.Rook }, PieceColor = piece.Color,
            PieceType = piece.Type, CapturedType = captured?.Type ?? PieceType.None, CaptureColor = captured?.Color ?? PieceColor.White,
            CaptureSquare = captureSquare,
            Type = MoveType.Promotion, PromotionType = PieceType.Rook
        };
        var b = new MoveInfo
        {
            Move = new() { From = from, To = to, Promotion = PieceType.Bishop }, PieceColor = piece.Color,
            PieceType = piece.Type, CapturedType = captured?.Type ?? PieceType.None, CaptureColor = captured?.Color ?? PieceColor.White,
            CaptureSquare = captureSquare,
            Type = MoveType.Promotion, PromotionType = PieceType.Bishop
        };
        var n = new MoveInfo
        {
            Move = new() { From = from, To = to, Promotion = PieceType.Knight }, PieceColor = piece.Color,
            PieceType = piece.Type, CapturedType = captured?.Type ?? PieceType.None, CaptureColor = captured?.Color ?? PieceColor.White,
            CaptureSquare = captureSquare,
            Type = MoveType.Promotion, PromotionType = PieceType.Knight
        };
        
        moves.AddRange([q,r,b,n]);
    }

    private static void AddCastleMoves(Board b, List<MoveInfo> moves, Position from, Piece piece)
    {
        var homeRank = piece.Color.HomeRank(PieceType.King);
        if (from.x != 5 || from.y != homeRank) return;

        if (IsInCheck(b, piece.Color)) return;

        bool kingSideRight = piece.Color == PieceColor.White ? b.WhiteKingSideCastle : b.BlackKingSideCastle;
        if (kingSideRight)
        {
            var rFrom = new Position(8,homeRank);
            var transit = new Position(6,homeRank);
            var kTo = new Position(7,homeRank);

            if (b.PieceAt(rFrom).Type == PieceType.Rook
                && b.PieceAt(rFrom).Color == piece.Color
                && b.IsEmpty(transit)
                && b.IsEmpty(kTo)
                && !IsSquareAttacked(b,transit,piece.Color.Other())
                && !IsSquareAttacked(b,kTo,piece.Color.Other()))
            {
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = kTo },
                    PieceType = piece.Type, PieceColor = piece.Color,
                    Type = MoveType.CastleKingSide
                });
            }
        }
        bool queenSideRight = piece.Color == PieceColor.White ? b.WhiteQueenSideCastle : b.BlackQueenSideCastle;
        if (queenSideRight)
        {
            var rFrom = new Position(1,homeRank);
            var bSquare = new Position(2,homeRank);
            var transit = new Position(4,homeRank);
            var kTo = new Position(3,homeRank);

            if (b.PieceAt(rFrom).Type == PieceType.Rook
                && b.PieceAt(rFrom).Color == piece.Color
                && b.IsEmpty(bSquare)
                && b.IsEmpty(transit)
                && b.IsEmpty(kTo)
                && !IsSquareAttacked(b,transit,piece.Color.Other())
                && !IsSquareAttacked(b,kTo,piece.Color.Other()))
            {
                moves.Add(new MoveInfo
                {
                    Move = new() { From = from, To = kTo },
                    PieceType = piece.Type, PieceColor = piece.Color,
                    Type = MoveType.CastleQueenSide
                });
            }
        }
    }

    public static bool IsSquareAttacked(_BoardState b, Position target, PieceColor attacker)
    {
        int pdy = attacker == PieceColor.Black ? -1 : 1;
        foreach (int dx in new[] { -1, 1 })
        {
            var src = new Position(target.x+dx,target.y-pdy);
            if (!src.IsOnBoard) continue;
            var piece = b.Get(src.ToIndex());
            if (piece.Type == PieceType.Pawn && piece.Color == attacker) return true;
        }

        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var src = target.Offset(dx,dy);
            if (!src.IsOnBoard) continue;
            var piece = b.Get(src.ToIndex());
            if (piece.Type == PieceType.Knight && piece.Color == attacker) return true;
        }
        
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var src = target.Offset(dx,dy);
            if (!src.IsOnBoard) continue;
            var piece = b.Get(src.ToIndex());
            if (piece.Type == PieceType.King && piece.Color == attacker) return true;
        }

        foreach (var (dx,dy) in SliderStraightOffsets)
        {
            if (RayHasAttacker(b,target,dx,dy,attacker,PieceType.Rook,PieceType.Queen))
                return true;
        }

        foreach (var (dx,dy) in SliderDiagonalOffsets)
        {
            if (RayHasAttacker(b,target,dx,dy,attacker,PieceType.Bishop,PieceType.Queen))
                return true;
        }
        
        return false;
    }

    public static bool IsSquareAttacked(Board b, Position target, PieceColor attacker)
    {
        // pawns
        int pdy = attacker == PieceColor.Black ? -1 : 1;
        foreach (int dx in new[] { -1, 1 })
        {
            var src = new Position(target.x + dx, target.y - pdy);
            if (!src.IsOnBoard) continue;
            var piece = b.PieceAt(src);
            if (piece.Type == PieceType.Pawn && piece.Color == attacker) return true;
        }
        
        // knights
        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var src = target.Offset(dx, dy);
            if (!src.IsOnBoard) continue;
            var piece = b.PieceAt(src);
            if (piece.Type == PieceType.Knight && piece.Color == attacker) return true;
        }

        // king (you get the point)
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var src = target.Offset(dx, dy);
            if (!src.IsOnBoard) continue;
            var piece = b.PieceAt(src);
            if (piece.Type == PieceType.King && piece.Color == attacker) return true;
        }

        foreach (var (dx, dy) in SliderStraightOffsets)
        {
            if (RayHasAttacker(b, target, dx, dy, attacker, PieceType.Rook, PieceType.Queen))
                return true;
        }
        foreach (var (dx, dy) in SliderDiagonalOffsets)
        {
            if (RayHasAttacker(b, target, dx, dy, attacker, PieceType.Bishop, PieceType.Queen))
                return true;
        }

        return false;
    }
    
    private static bool RayHasAttacker(Board b, Position from, int dx, int dy, PieceColor attacker, PieceType pTypeA, PieceType pTypeB)
    {
        var cur = from.Offset(dx, dy);
        while (cur.IsOnBoard)
        {
            var piece = b.PieceAt(cur);
            if (piece.Type != PieceType.None)
            {
                if (piece.Color == attacker && (piece.Type == pTypeA || piece.Type == pTypeB))
                    return true;
                return false;
            }
            cur = cur.Offset(dx,dy);
        }
        return false;
    }
    
    private static bool RayHasAttacker(_BoardState b, Position from, int dx, int dy, PieceColor attacker, PieceType pTypeA, PieceType pTypeB)
    {
        var cur = from.Offset(dx,dy);
        while (cur.IsOnBoard)
        {
            var piece = b.Get(cur.ToIndex());
            if (piece != 0)
            {
                if (piece.Color == attacker && (piece.Type == pTypeA || piece.Type == pTypeB))
                    return true;
                return false;
            }
            cur = cur.Offset(dx,dy);
        }
        return false;
    }
}