using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Support;

/// <summary>
/// Theory data sources backed by the reference corpus.
/// </summary>
public static class CorpusData
{
    /// <summary>
    /// One entry per reference position: the FEN and the comma separated list of legal moves.
    /// </summary>
    public static IEnumerable<object[]> LegalMoveSets()
    {
        foreach (var position in ReferenceCorpus.Positions)
            yield return new object[] { position.Fen, string.Join(",", position.LegalMoves) };
    }

    /// <summary>
    /// One entry per reference position: the FEN and the expected perft(2) node count.
    /// </summary>
    public static IEnumerable<object[]> Perft2Counts()
    {
        foreach (var position in ReferenceCorpus.Positions)
            yield return new object[] { position.Fen, position.Perft2 };
    }

    /// <summary>
    /// One entry per reference position: the FEN.
    /// </summary>
    public static IEnumerable<object[]> Fens()
    {
        foreach (var position in ReferenceCorpus.Positions)
            yield return new object[] { position.Fen };
    }

    /// <summary>
    /// One entry per reference position and legal move: the position FEN, the move and
    /// the FEN that the position has to have after the move was played.
    /// </summary>
    public static IEnumerable<object[]> MovesAndResultingPositions()
    {
        foreach (var position in ReferenceCorpus.Positions)
        foreach (var (uci, resultingFen) in position.After)
            yield return new object[] { position.Fen, uci, resultingFen };
    }

    /// <summary>
    /// The perft reference positions: name, FEN, depth and the expected node count.
    /// </summary>
    public static IEnumerable<object[]> PerftCounts()
    {
        foreach (var reference in ReferenceCorpus.PerftPositions)
        foreach (var (depth, count) in reference.Depths)
            yield return new object[] { reference.Name, reference.Fen, depth, count };
    }
}
