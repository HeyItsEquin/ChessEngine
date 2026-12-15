using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

/// <summary>
/// Verifies that a move is applied correctly: the resulting position has to match the
/// position the reference implementation produces for the same move.
/// </summary>
public class MoveApplicationTests
{
    [Theory]
    [MemberData(nameof(CorpusData.MovesAndResultingPositions), MemberType = typeof(CorpusData))]
    public void ApplyingAMove_ProducesTheExpectedPosition(string fen, string uci, string expectedFen)
    {
        var engine = Engine.CreateFromFen(fen);

        if (engine.Status == GameStatus.Finished)
        {
            // The engine already ended the game, a draw by insufficient material for
            // example, so there is nothing left to play.
            Assert.NotEqual(GameOutcome.None, engine.Outcome);
            return;
        }

        var result = engine.TryMoveUci(uci);

        Assert.True(result.Success, $"The engine refused the legal move '{uci}' in position {fen}.");
        Assert.Equal(expectedFen, engine.Fen);
    }
}
