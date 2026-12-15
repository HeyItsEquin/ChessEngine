using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

/// <summary>
/// Perft counts the leaf nodes of the legal move tree. It is the classic regression
/// net for a chess engine: any mistake in move generation or move application shows up
/// as a wrong node count.
/// </summary>
public class PerftTests
{
    [Theory]
    [MemberData(nameof(CorpusData.PerftCounts), MemberType = typeof(CorpusData))]
    public void Perft_MatchesTheReferenceNodeCount(string name, string fen, int depth, long expected)
    {
        var nodes = Perft.Run(fen, depth);

        Assert.True(expected == nodes,
            $"Perft({depth}) for '{name}' was {nodes} but should be {expected}. Position: {fen}");
    }

    [Theory]
    [MemberData(nameof(CorpusData.Perft2Counts), MemberType = typeof(CorpusData))]
    public void Perft2_MatchesTheReferenceNodeCount(string fen, long expected)
    {
        var nodes = Perft.Run(fen, 2);

        Assert.True(expected == nodes,
            $"Perft(2) was {nodes} but should be {expected}. Position: {fen}");
    }

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 2)]
    [InlineData("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1", 2)]
    public void Perft_ThroughThePublicApi_AgreesWithTheInternalImplementation(string fen, int depth)
    {
        // Note: the public API stops at automatic draws (the engine ends the game itself),
        // so positions that run into a dead position are not used here.
        var viaPublicApi = Perft.RunPublic(fen, depth);
        var viaInternals = Perft.Run(fen, depth);

        Assert.Equal(viaInternals, viaPublicApi);
    }
}
