using ChessEngine.Core;

namespace ChessEngine.Tests.Support;

/// <summary>
/// Perft (performance test): counts the leaf nodes of the legal move tree.
/// </summary>
/// <remarks>
/// Two implementations are provided on purpose:
/// <list type="bullet">
/// <item><see cref="Run(Board,int)"/> works on the internal board representation and is fast.</item>
/// <item><see cref="RunPublic(string,int)"/> goes through the public engine API and therefore also
/// verifies that the public move application path agrees with the internal one.</item>
/// </list>
/// The public variant has no undo, so every line is replayed from the root position.
/// </remarks>
internal static class Perft
{
    /// <summary>
    /// Counts leaf nodes of the legal move tree using the internal board representation.
    /// </summary>
    public static long Run(Board board, int depth)
    {
        if (depth < 0) throw new ArgumentOutOfRangeException(nameof(depth));

        if (depth == 0) return 1;

        long total = 0;
        foreach (var move in MoveGeneration.GenerateLegalMoves(board, board.SideToMove))
        {
            var copy = board.Clone();
            copy.ApplyMove(move);
            total += Run(copy, depth - 1);
        }

        return total;
    }

    /// <summary>
    /// Counts leaf nodes of the legal move tree using only the public engine API.
    /// </summary>
    public static long RunPublic(string fen, int depth)
    {
        if (depth < 0) throw new ArgumentOutOfRangeException(nameof(depth));

        if (depth == 0) return 1;

        long total = 0;
        foreach (var uci in LegalMoveUcis(fen))
            total += CountPublic(fen, [uci], depth - 1);

        return total;
    }

    /// <summary>
    /// Counts leaf nodes of the legal move tree using only the public engine API.
    /// </summary>
    public static long RunPublic(Engine engine, int depth)
        => RunPublic(engine.Fen, depth);

    private static long CountPublic(string rootFen, List<string> prefix, int depth)
    {
        if (depth == 0) return 1;

        var engine = Engine.CreateFromFen(rootFen);

        foreach (var uci in prefix)
        {
            // The engine ends the game on its own when a draw rule kicks in. From that
            // point on there are no more moves to play.
            if (engine.Status != GameStatus.Running) return 0;

            var result = engine.TryMoveUci(uci);
            if (!result.Success)
                throw new InvalidOperationException(
                    $"The engine refused its own legal move '{uci}' in position {rootFen}.");
        }

        if (engine.Status != GameStatus.Running) return 0;

        long total = 0;
        foreach (var move in engine.LegalMoves)
        {
            var next = new List<string>(prefix) { move.Move.Uci };
            total += CountPublic(rootFen, next, depth - 1);
        }

        return total;
    }

    private static List<string> LegalMoveUcis(string fen)
    {
        var engine = Engine.CreateFromFen(fen);
        return engine.LegalMoves.Select(m => m.Move.Uci).ToList();
    }

    /// <summary>
    /// Runs perft from a FEN string using the internal representation.
    /// </summary>
    public static long Run(string fen, int depth) => Run(Fen.Parse(fen), depth);
}
