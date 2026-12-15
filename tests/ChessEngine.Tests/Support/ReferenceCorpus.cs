using System.Reflection;
using System.Text.Json;

namespace ChessEngine.Tests.Support;

/// <summary>
/// A single legal position taken from the reference corpus.
/// The expected legal moves are produced by an independent rules implementation
/// (python-chess), so they describe the *correct* answer, not the current
/// behaviour of the engine.
/// </summary>
public sealed class ReferencePosition
{
    public string Fen { get; set; } = "";
    public string SideToMove { get; set; } = "";
    public List<string> LegalMoves { get; set; } = [];

    /// <summary>
    /// The position (as FEN) after every legal move, keyed by the UCI of the move.
    /// Used to verify that the engine applies moves correctly.
    /// </summary>
    public Dictionary<string, string> After { get; set; } = [];

    public long Perft2 { get; set; }
    public string? Outcome { get; set; }
    public List<string> Tags { get; set; } = [];

    /// <summary>True when the position contains a piece that can be promoted.</summary>
    public bool HasPromotion => Tags.Contains("promotion-available");

    /// <summary>True when the side to move is in check.</summary>
    public bool InCheck => Tags.Contains("in-check");

    /// <summary>True when the side to move has no legal move at all.</summary>
    public bool Terminal => Tags.Contains("checkmate") || Tags.Contains("stalemate");

    public override string ToString() => Fen;
}

/// <summary>
/// Perft reference data: a position plus the authoritative node counts per depth.
/// </summary>
public sealed class PerftReference
{
    public string Name { get; set; } = "";
    public string Fen { get; set; } = "";
    public Dictionary<string, long> Counts { get; set; } = [];

    public IEnumerable<(int Depth, long Count)> Depths =>
        Counts.OrderBy(kv => int.Parse(kv.Key)).Select(kv => (int.Parse(kv.Key), kv.Value));
}

/// <summary>
/// Loads the reference corpus that ships as an embedded resource.
/// </summary>
public static class ReferenceCorpus
{
    private sealed class Corpus
    {
        public string GeneratedBy { get; set; } = "";
        public List<PerftReference> PerftPositions { get; set; } = [];
        public List<ReferencePosition> Positions { get; set; } = [];
    }

    private static readonly Lazy<Corpus> Lazy = new(Load);

    /// <summary>Positions with the authoritative set of legal moves.</summary>
    public static IReadOnlyList<ReferencePosition> Positions => Lazy.Value.Positions;

    /// <summary>Positions with authoritative perft node counts.</summary>
    public static IReadOnlyList<PerftReference> PerftPositions => Lazy.Value.PerftPositions;

    /// <summary>Human readable description of where the data came from.</summary>
    public static string GeneratedBy => Lazy.Value.GeneratedBy;

    /// <summary>All positions that carry the given tag, e.g. "in-check".</summary>
    public static IEnumerable<ReferencePosition> Tagged(string tag)
        => Positions.Where(p => p.Tags.Contains(tag));

    private static Corpus Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("reference_corpus.json", StringComparison.OrdinalIgnoreCase));

        if (name is null)
            throw new InvalidOperationException(
                "The embedded reference corpus (reference_corpus.json) is missing. " +
                "Regenerate it with: python3 tests/tools/generate_reference_corpus.py");

        using var stream = assembly.GetManifestResourceStream(name)!;
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var corpus = JsonSerializer.Deserialize<Corpus>(stream, options)
                     ?? throw new InvalidOperationException("The reference corpus could not be parsed.");

        if (corpus.Positions.Count == 0)
            throw new InvalidOperationException("The reference corpus contains no positions.");

        return corpus;
    }
}
