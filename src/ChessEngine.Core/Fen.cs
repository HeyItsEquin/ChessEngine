using System.Text.RegularExpressions;

namespace ChessEngine.Core;

internal readonly record struct FenState(
    string Placement,
    string SideToMove,
    string Castling,
    string EnPassant,
    int HalfMoves,
    int FullMoves
);

/// <summary>
/// Thrown whenever an FEN string was invalid in some way
/// </summary>
public class FenParseException(string msg = "") : Exception(msg) { }

internal static class Fen
{
    internal static string GetRank(int rank, Board b)
    {
        var str = "";
        int currentRun = 0;
        foreach (var piece in b.GetRank(rank))
        {
            if (piece.IsNone) currentRun++;
            else
            {
                if (currentRun > 0)
                {
                    str += currentRun.ToString();
                    currentRun = 0;
                }
                str += piece.FenIndicator;
            }
        }
        if (currentRun > 0)
            str += currentRun.ToString();
        return str;
    }
    
    internal static string GetBoardPositions(Board b)
    {
        var str = "";
        for (var i = 8; i >= 1; i--)
        {
            str += $"{GetRank(i,b)}/";
        }
        return str.TrimEnd('/');
    }
    
    internal static string GetCastlingRights(Board b)
    {
        var str = "";
        // "Clean" castling rights to prevent malformed FEN strings from fucking shit up
        if (b.WhiteKingSideCastle && HasCastleRook(b,PieceColor.White,8) && HasCastleKing(b,PieceColor.White)) str += "K";
        if (b.WhiteQueenSideCastle && HasCastleRook(b,PieceColor.White,1) && HasCastleKing(b,PieceColor.White)) str += "Q";
        if (b.BlackKingSideCastle && HasCastleRook(b,PieceColor.Black,8) && HasCastleKing(b,PieceColor.Black)) str += "k";
        if (b.BlackQueenSideCastle && HasCastleRook(b,PieceColor.Black,1) && HasCastleKing(b,PieceColor.Black)) str += "q";
        return str == "" ? "-" : str;
    }
    
    private static bool HasCastleRook(Board b, PieceColor color, int x)
    {
        var rank = color.HomeRank(PieceType.Rook);
        var piece = b.PieceAt(new Position(x,rank));
        return piece.Type == PieceType.Rook && piece.Color == color;
    }

    private static bool HasCastleKing(Board b, PieceColor color)
    {
        var rank = color.HomeRank(PieceType.King);
        var piece = b.PieceAt(new Position(5,rank));
        return piece.Type == PieceType.King && piece.Color == color;
    }

    public static string GetFen(Engine engine)
        => GetFen(engine.Board);

    internal static string GetFen(Board b)
    {
        var positions = GetBoardPositions(b);
        var toMove = b.SideToMove == PieceColor.White ? "w" : "b";
        var castlingRights = GetCastlingRights(b);
        var enPassant = HasLegalEnPassant(b) ? b.EnPassantTarget!.Value.ToString() : "-";
        var halfMoves = b.HalfMoves;
        var fullMoves = b.Moves;
        return string.Join(' ', positions, toMove, castlingRights, enPassant, halfMoves, fullMoves);
    }
    
    internal static string GetPositionKey(Board b)
    {
        var positions = GetBoardPositions(b);
        var toMove = b.SideToMove == PieceColor.White ? "w" : "b";
        var castlingRights = GetCastlingRights(b);
        var enPassant = HasLegalEnPassant(b) ? b.EnPassantTarget!.Value.ToString() : "-";
        return string.Join(' ', positions, toMove, castlingRights, enPassant);
    }

    private static bool HasLegalEnPassant(Board b)
    {
        if (b.EnPassantTarget is null)
            return false;
        var ep = b.EnPassantTarget.Value;
        var pusher = ep.y == 6 ? PieceColor.Black : PieceColor.White;
        if (pusher == b.SideToMove) return false;
        return b.HasLegalEnPassantCapture(ep,pusher);
    }
    
    internal static Board Parse(string fen)
    {
        var sections = fen.Split(" ", StringSplitOptions.RemoveEmptyEntries);
        if (sections.Length != 6) throw new FenParseException($"FEN String doesn't have correct number of sections (Expected 6, Got {sections.Length})");
        
        if (!int.TryParse(sections[4], out var halfMoves)) throw new FenParseException($"FEN Section 5 must be a valid integer");
        if (!int.TryParse(sections[5], out var fullMoves)) throw new FenParseException($"FEN Section 6 must be a valid integer");
        
        var state = new FenState(sections[0],sections[1],sections[2],sections[3],halfMoves,fullMoves);

        if (state.HalfMoves < 0) throw new FenParseException($"Half move counter may not be negative");
        if (state.FullMoves < 0) throw new FenParseException($"Move counter may not be negative");

        if (!ValidPlacement(state.Placement)) throw new FenParseException($"Invalid piece placement: '{state.Placement}'");
        if (state.SideToMove != "w" && state.SideToMove != "b") throw new FenParseException($"Side to move must be one of 'w' or 'b'");
        if (!ValidEnPassant(state.EnPassant)) throw new FenParseException($"Invalid en passant target: {state.EnPassant}");
        if (!ValidCastleRights(state.Castling)) throw new FenParseException($"Invalid castling rights: {state.Castling}");

        var castleRights = GetCastleRights(state.Castling);
        Board b = new()
        {
            SideToMove = state.SideToMove == "w" ? PieceColor.White : PieceColor.Black,
            HalfMoves = halfMoves,
            Moves = fullMoves,
            EnPassantTarget = Position.FromUCI(state.EnPassant),
            WhiteKingSideCastle = castleRights[0],
            WhiteQueenSideCastle = castleRights[1],
            BlackKingSideCastle = castleRights[2],
            BlackQueenSideCastle = castleRights[3],
            Initialized = true,
        };
        
        var field = FieldFromPlacement(state.Placement);
        b.SetField(field);

        return b;
    }

    internal static bool TryParse(string fen, out Board? board)
    {
        board = null;
        try
        {
            board = Parse(fen);
            return true;
        } catch (Exception) { return false; }
    }

    private static bool[] GetCastleRights(string rights)
    {
        bool[] rightsList = [false,false,false,false];
        foreach (var c in rights)
        {
            if (c == 'K') rightsList[0] = true; 
            if (c == 'Q') rightsList[1] = true;
            if (c == 'k') rightsList[2] = true;
            if (c == 'q') rightsList[3] = true;
        }
        return rightsList;
    }
    private static Piece[] FieldFromPlacement(string placement)
    {
        var field = new List<Piece>();

        var ranks = placement.Split("/", StringSplitOptions.RemoveEmptyEntries);
        for (var ri = ranks.Length-1; ri >= 0; ri--)
        {
            foreach (var piece in ranks[ri])
            {
                if (int.TryParse(piece.ToString(), out var emptySpan))
                {
                    for (var i = 0; i < emptySpan; i++)
                        field.Add(new(PieceType.None,PieceColor.White));
                }
                else
                    field.Add(Piece.FromIndicator(piece.ToString()));
            }
        }
        
        return field.ToArray();
    }

    private static bool ValidCastleRights(string rights)
    {
        if (rights == "-") return true;

        var mask = 0;
        foreach (var c in rights)
        {
            var bit = c switch { 'K' => 1, 'Q' => 2, 'k' => 4, 'q' => 8, _ => 0 };
            if (bit == 0) return false;
            if ((mask & bit) != 0) return false;
            mask |= bit;
        }
        return true;
    }
    private static bool ValidEnPassant(string ep)
    {
        if (Position.FromUCI(ep) is Position p)
            return p.y == 3 || p.y == 6;
        return ep == "-";
    }
    private static bool ValidPlacement(string placement)
    {
        var ranks = placement.Split("/", StringSplitOptions.RemoveEmptyEntries);
        if (ranks.Length != 8)
            return false;

        var whiteKings = Regex.Matches(placement, "K").Count;
        var blackKings = Regex.Matches(placement, "k").Count;

        if (whiteKings != 1 || blackKings != 1) return false;

        foreach (var rank in ranks)
        {
            var count = 0;
            var i = 0;
            while (i < rank.Length)
            {
                var c = rank[i];

                if (c is >= '1' and <= '8')
                {
                    if (i+1 < rank.Length && rank[i+1] is >= '0' and <= '9') return false;
                    count += c - '0';
                }
                else if ("PNBRQKpnbrqk".Contains(c))
                    count++; 
                else
                    return false;
                i++;
            }
            if (count != 8) return false;
        }
        return true;
    }
}
