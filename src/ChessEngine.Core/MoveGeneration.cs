using ChessEngine.Core.Pieces;

namespace ChessEngine.Core;

internal class MoveGeneration
{
    public static readonly (int dx, int dy)[] SliderStraightOffsets = [ (-1,0),(1,0),(0,1),(0,-1) ];
    public static readonly (int dx, int dy)[] SliderDiagonalOffsets = [ (-1,1),(1,1),(1,-1),(-1,-1) ];
    public static readonly (int dx, int dy)[] KnightMoveOffsets = [ (-2,1),(-1,2),(1,2),(2,1),(-2,-1),(-1,-2),(1,-2),(2,-1) ];
    public static readonly (int dx, int dy)[] KingMoveOffsets = [ (-1,1),(0,1),(1,1),(1,0),(1,-1),(0,-1),(-1,-1),(-1,0) ];
    
    public static bool IsInCheck(Board b, PieceColor color)
    {
        var king = b.FindKing(color);
        if (king is null) return false;
        var opponent = color == PieceColor.White ? PieceColor.Black : PieceColor.White;
        return IsSquareAttacked(b, (Position)king, opponent);
    }
    
    public static bool IsCheckmate(Board b, PieceColor color)
        => IsInCheck(b, color) && GenerateLegalMoves(b, color).Count == 0;

    public static bool IsStalemate(Board b, PieceColor color)
        => !IsInCheck(b, color) && GenerateLegalMoves(b, color).Count == 0;

    public static List<Move> GenerateLegalMoves(Board b, PieceColor color)
    {
        var legal = new List<Move>();

        foreach (var move in GeneratePseudoLegalMoves(b, color))
        {
            var copy = b.Clone();
            copy.ApplyMove(move);

            var king = copy.FindKing(color);
            if (king is null) continue;

            var opponent = color == PieceColor.White ? PieceColor.Black : PieceColor.White;
            if (!IsSquareAttacked(copy, (Position)king, opponent))
                legal.Add(move);
        }

        return legal;
    }

    private static List<Move> GeneratePseudoLegalMoves(Board b, PieceColor c)
    {
        var moves = new List<Move>();

        for(int y = 1; y <= 8; y++)
        for(int x = 1; x <= 8; x++)
        {
            var from = new Position(x,y);
            var piece = b.PieceAt(from);
            if (piece is null || piece.Color != c) continue;

            switch(piece.Type)
            {
                case PieceType.Pawn:
                    AddPawnMoves(b, moves, from, piece);
                    break;    
                case PieceType.Knight:
                    AddKnightMoves(b, moves, from, piece);
                    break;
                case PieceType.Bishop:
                    AddSliderMoves(b, moves, from, piece, SliderDiagonalOffsets);
                    break;
                case PieceType.Rook:
                    AddSliderMoves(b, moves, from, piece, SliderStraightOffsets);
                    break;
                case PieceType.Queen:
                    AddSliderMoves(b, moves, from, piece, SliderDiagonalOffsets.Concat(SliderStraightOffsets).ToArray());
                    break;
                case PieceType.King:
                    AddKingMoves(b, moves, from, piece);
                    AddCastleMoves(b, moves, from, piece);
                    break;
            } 
        }
        
        return [.. moves.Where((move) => !(move.IsCapture && move.Captured!.Type == PieceType.King))];
    }
    
    private static void AddSliderMoves(Board b, List<Move> moves, Position from, Piece piece, (int,int)[] dirs)
    {
        foreach (var (dx, dy) in dirs)
        {
            var cur = from.Offset(dx, dy);
            while (cur.IsOnBoard)
            {
                var target = b.PieceAt(cur);

                if (target is null)
                {
                    moves.Add(new Move { From = from, To = cur, Piece = piece });
                }
                else
                {
                    if (target.Color != piece.Color)
                    {
                        moves.Add(new Move
                        {
                            From = from, To = cur, Piece = piece,
                            Captured = target, CaptureSquare = cur
                        });
                    }
                    break;
                }
                
                cur = cur.Offset(dx, dy);
            }
        }
    }

    private static void AddKnightMoves(Board b, List<Move> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var to = from.Offset(dx, dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);
            if (target is null)
                moves.Add(new Move { From = from, To = to, Piece = piece });
            else if (target.Color != piece.Color)
                moves.Add(new Move { From = from, To = to, Piece = piece, Captured = target, CaptureSquare = to });
        }
    } 
    
    private static void AddKingMoves(Board b, List<Move> moves, Position from, Piece piece)
    {
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);
            if (target is null)
                moves.Add(new Move { From = from, To = to, Piece = piece });
            else if (target.Color != piece.Color)
                moves.Add(new Move { From = from, To = to, Piece = piece, Captured = target, CaptureSquare = to });
        }
    }
    
    private static void AddPawnMoves(Board b, List<Move> moves, Position from, Piece piece)
    {
        int dy = piece.Color == PieceColor.Black ? -1 : 1;
        int startRank = piece.Color == PieceColor.Black ? 7 : 2;

        var one = from.Offset(0,dy);
        if (b.IsEmpty(one))
        {
            if (one.y is 8 or 1)
                AddPromotionMoves(moves,from,one,piece,null,null);
            else
                moves.Add(new Move { From = from, To = one, Piece = piece });

            if (from.y == startRank)
            {
                var two = from.Offset(0, dy*2);
                if (b.IsEmpty(two))
                {
                    moves.Add(new Move { From = from, To = two, Piece = piece, Type = MoveType.DoublePawnPush });
                }
            }
        } 


        foreach (int dx in new[] { -1, 1 })
        {
            var to = from.Offset(dx,dy);
            if (!to.IsOnBoard) continue;

            var target = b.PieceAt(to);

            if (target is not null && target.Color != piece.Color)
            {
                if (to.y is 8 or 1)
                    AddPromotionMoves(moves,from,to,piece,target,to);
                else
                    moves.Add(new Move { From = from, To = to, Piece = piece, Captured = target, CaptureSquare = to });
            }
            else if (target is null && b.EnPassantTarget is Position ep && ep == to)
            {
                var victim = b.PieceAt(to.Offset(0, -dy));
                moves.Add(new Move
                {
                   From = from, To = to, Piece = piece,
                   Captured = victim, CaptureSquare = to.Offset(0,-dy),
                   Type = MoveType.EnPassant 
                });
            }
        }
    }
    
    private static void AddPromotionMoves(List<Move> moves, Position from, Position to, Piece piece, Piece? captured, Position? captureSquare)
    {
        var q = new Move
        {
            From = from, To = to, Piece = piece,
            Captured = captured, CaptureSquare = captureSquare,
            Type = MoveType.Promotion, Promotion = PieceType.Queen  
        };
        var r = new Move
        {
            From = from, To = to, Piece = piece,
            Captured = captured, CaptureSquare = captureSquare,
            Type = MoveType.Promotion, Promotion = PieceType.Rook  
        };
        var b = new Move
        {
            From = from, To = to, Piece = piece,
            Captured = captured, CaptureSquare = captureSquare,
            Type = MoveType.Promotion, Promotion = PieceType.Bishop
        };
        var n = new Move
        {
            From = from, To = to, Piece = piece,
            Captured = captured, CaptureSquare = captureSquare,
            Type = MoveType.Promotion, Promotion = PieceType.Knight
        };
        
        moves.AddRange([q,r,b,n]);
    }
    
    private static void AddCastleMoves(Board b, List<Move> moves, Position from, Piece piece)
    {
        bool isWhite = piece.Color == PieceColor.White;
        int homeRank = isWhite ? 1 : 8;
        
        if (from.x != 5 || from.y != homeRank) return;

        var opponent = isWhite ? PieceColor.Black : PieceColor.White;

        if (IsInCheck(b, piece.Color)) return;

        bool kingSideRight = isWhite ? b.WhiteKingSideCastle : b.BlackKingSideCastle;
        if (kingSideRight)
        {
            var rFrom = new Position(8, homeRank);
            var transit = new Position(6, homeRank);
            var kTo = new Position(7, homeRank);

            if (b.PieceAt(rFrom) is Rook
                && b.IsEmpty(transit)
                && b.IsEmpty(kTo)
                && !IsSquareAttacked(b, transit, opponent)
                && !IsSquareAttacked(b, kTo, opponent))
            {
                moves.Add(new Move
                {
                    From = from, To = kTo, Piece = piece,
                    Type = MoveType.CastleKingSide
                });
            }

        }
        bool queenSideRight = isWhite ? b.WhiteQueenSideCastle : b.BlackQueenSideCastle;
        if (queenSideRight)
        {
            var rFrom = new Position(1, homeRank);
            var bSquare = new Position(2, homeRank);
            var transit = new Position(4, homeRank);
            var kTo = new Position(3, homeRank);

            if (b.PieceAt(rFrom) is Rook
                && b.IsEmpty(bSquare)
                && b.IsEmpty(transit)
                && b.IsEmpty(kTo)
                && !IsSquareAttacked(b,transit,opponent)
                && !IsSquareAttacked(b,kTo,opponent))
            {
                moves.Add(new Move
                {
                    From = from, To = kTo, Piece = piece,
                    Type = MoveType.CastleQueenSide
                });
            }
        }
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
            if (piece is Pawn p && p.Color == attacker) return true;
        }
        
        // knights
        foreach (var (dx, dy) in KnightMoveOffsets)
        {
            var src = target.Offset(dx, dy);
            if (!src.IsOnBoard) continue;
            var piece = b.PieceAt(src);
            if (piece is Knight n && n.Color == attacker) return true;
        }

        // king (you get the point)
        foreach (var (dx, dy) in KingMoveOffsets)
        {
            var src = target.Offset(dx, dy);
            if (!src.IsOnBoard) continue;
            var piece = b.PieceAt(src);
            if (piece is King k && k.Color == attacker) return true;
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
            if (piece is not null)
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