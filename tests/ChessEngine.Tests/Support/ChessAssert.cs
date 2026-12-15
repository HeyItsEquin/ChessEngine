using ChessEngine.Core;

namespace ChessEngine.Tests.Support;

/// <summary>
/// Assertion helpers shared by the test suite.
/// </summary>
public static class ChessAssert
{
    /// <summary>
    /// Asserts that the engine produces exactly the expected set of legal moves.
    /// </summary>
    public static void LegalMovesEqual(Engine engine, IEnumerable<string> expected, string? context = null)
    {
        var actual = engine.LegalMoves
            .Select(m => m.Move.Uci)
            .OrderBy(u => u, StringComparer.Ordinal)
            .ToList();

        var wanted = expected
            .OrderBy(u => u, StringComparer.Ordinal)
            .ToList();

        if (actual.SequenceEqual(wanted, StringComparer.Ordinal)) return;

        var missing = wanted.Except(actual, StringComparer.Ordinal).ToList();
        var extra = actual.Except(wanted, StringComparer.Ordinal).ToList();

        var message =
            $"Legal moves do not match the reference implementation.{Environment.NewLine}" +
            $"  Position : {engine.Fen}{Environment.NewLine}" +
            (context is null ? "" : $"  Context  : {context}{Environment.NewLine}") +
            $"  Missing  : {(missing.Count == 0 ? "<none>" : string.Join(", ", missing))}{Environment.NewLine}" +
            $"  Unexpected: {(extra.Count == 0 ? "<none>" : string.Join(", ", extra))}";

        Assert.Fail(message);
    }

    /// <summary>
    /// Asserts that a move is legal in the given position.
    /// </summary>
    public static void AssertIsLegal(Engine engine, string uci)
    {
        var legal = engine.LegalMoves.Select(m => m.Move.Uci).ToList();
        Assert.True(legal.Contains(uci),
            $"Move '{uci}' is not legal in position {engine.Fen}. Legal moves: {string.Join(", ", legal)}");
    }

    /// <summary>
    /// Asserts that the engine is not in check for the given side (i.e. the king is safe).
    /// </summary>
    public static void AssertNotInCheck(Engine engine, PieceColor color)
    {
        var board = Fen.Parse(engine.Fen);
        Assert.False(MoveGeneration.IsInCheck(board, color),
            $"Expected {color.GetName()} not to be in check in position {engine.Fen}");
    }

    /// <summary>
    /// Asserts that the engine is in check for the given side.
    /// </summary>
    public static void AssertInCheck(Engine engine, PieceColor color)
    {
        var board = Fen.Parse(engine.Fen);
        Assert.True(MoveGeneration.IsInCheck(board, color),
            $"Expected {color.GetName()} to be in check in position {engine.Fen}");
    }
}
