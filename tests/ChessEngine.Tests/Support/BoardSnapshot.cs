using System.Text;
using ChessEngine.Core;

namespace ChessEngine.Tests.Support;

/// <summary>
/// Captures the internal state of a <see cref="Board"/> so that two boards can be
/// compared for equality.
/// </summary>
/// <remarks>
/// The search relies on <c>ApplyMove</c>/<c>UndoLastMove</c> pairs instead of cloning
/// the board for every candidate move. If an undo does not restore the board exactly,
/// the search evaluates a different position than the one it thinks it is looking at,
/// which silently corrupts every score.
/// <para>
/// The state is captured in three separate parts, because the parts fail for different
/// reasons and a single combined comparison hides the cause:
/// </para>
/// <list type="bullet">
/// <item><description><see cref="Pieces"/> - the piece placement. A piece that vanishes
/// changes the material evaluation of a whole subtree and is the most damaging kind of
/// bug.</description></item>
/// <item><description><see cref="Counters"/> - the half move clock and the full move
/// number. A broken counter does not change the evaluation, but it does change the FEN
/// the engine reports and the draw detection that reads the half move clock.</description></item>
/// <item><description><see cref="Capture"/> - everything, including the en passant target
/// and the castling rights.</description></item>
/// </list>
/// </remarks>
internal static class BoardSnapshot
{
    /// <summary>
    /// Renders the piece placement of all 64 squares.
    /// </summary>
    internal static string Pieces(Board board)
    {
        var sb = new StringBuilder(64);
        foreach (var (_, piece) in board.EnumerateBoard())
            sb.Append(piece.IsNone ? '.' : piece.FenIndicator);
        return sb.ToString();
    }

    /// <summary>
    /// Renders the half move clock and the full move number.
    /// </summary>
    internal static string Counters(Board board)
        => $"half:{board.HalfMoves} full:{board.Moves}";

    /// <summary>
    /// Renders the complete state of the board as a single comparable string.
    /// </summary>
    /// <remarks>
    /// The en passant target is included verbatim (not filtered by "is the capture
    /// actually legal") because the raw target is part of the state that has to survive
    /// an undo.
    /// </remarks>
    internal static string Capture(Board board)
    {
        var sb = new StringBuilder(160);

        sb.Append("pieces:").Append(Pieces(board));
        sb.Append("| stm:").Append(board.SideToMove == PieceColor.White ? 'w' : 'b');
        sb.Append("| ep:").Append(board.EnPassantTarget?.ToString() ?? "-");
        sb.Append("| castle:");
        if (board.WhiteKingSideCastle) sb.Append('K');
        if (board.WhiteQueenSideCastle) sb.Append('Q');
        if (board.BlackKingSideCastle) sb.Append('k');
        if (board.BlackQueenSideCastle) sb.Append('q');
        sb.Append("| ").Append(Counters(board));

        return sb.ToString();
    }

    /// <summary>
    /// Counts the pieces of both colors, keyed by piece type.
    /// </summary>
    /// <remarks>
    /// Kept separate from <see cref="Pieces"/> because a lost or duplicated piece is the
    /// most damaging kind of undo bug and deserves a failure message of its own.
    /// </remarks>
    internal static string Material(Board board)
    {
        var counts = new Dictionary<(PieceColor Color, PieceType Type), int>();

        foreach (var (_, piece) in board.EnumerateBoard())
        {
            if (piece.IsNone) continue;
            var key = (piece.Color, piece.Type);
            counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
        }

        var sb = new StringBuilder();
        foreach (var color in new[] { PieceColor.White, PieceColor.Black })
        foreach (var type in new[]
                 {
                     PieceType.Pawn, PieceType.Knight, PieceType.Bishop,
                     PieceType.Rook, PieceType.Queen, PieceType.King
                 })
        {
            counts.TryGetValue((color, type), out var n);
            sb.Append(color == PieceColor.White ? 'w' : 'b')
              .Append(type.ToString().First())
              .Append('=').Append(n).Append(' ');
        }

        return sb.ToString().TrimEnd();
    }
}
