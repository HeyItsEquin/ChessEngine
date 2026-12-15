using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

/// <summary>
/// Tests for the draw rules: stalemate, dead positions, repetition and the move counters.
/// </summary>
public class DrawTests
{
    [Fact]
    public void Stalemate_EndsTheGameAsADraw()
    {
        var engine = Engine.CreateFromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.Stalemate, engine.Outcome);
        Assert.Empty(engine.LegalMoves);
    }

    [Fact]
    public void Checkmate_EndsTheGameWithAWinner()
    {
        var engine = Engine.CreateFromFen("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3");

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.Checkmate, engine.Outcome);
        Assert.Equal(PieceColor.Black, engine.Winner);
    }

    [Theory]
    [InlineData("8/8/8/4k3/8/8/8/4K3 w - - 0 1")]   // king against king
    [InlineData("8/8/8/4k3/8/8/8/4KB2 w - - 0 1")]  // king and bishop against king
    [InlineData("8/8/8/4k3/8/8/8/4KN2 w - - 0 1")]  // king and knight against king
    public void InsufficientMaterial_EndsTheGameAsADraw(string fen)
    {
        var engine = Engine.CreateFromFen(fen);

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.DrawInsufficientMaterial, engine.Outcome);
    }

    [Theory]
    [InlineData("8/8/8/4k3/8/8/8/4KR2 w - - 0 1")]  // king and rook against king
    [InlineData("8/8/8/4k3/8/8/8/3QK3 w - - 0 1")]  // king and queen against king
    [InlineData("8/8/8/4k3/8/8/8/4KP2 w - - 0 1")]  // king and pawn against king
    [InlineData("8/8/8/4k3/8/8/8/3NKN2 w - - 0 1")] // knight against knight is not dead
    public void SufficientMaterial_KeepsTheGameRunning(string fen)
    {
        var engine = Engine.CreateFromFen(fen);

        Assert.Equal(GameStatus.Running, engine.Status);
        Assert.Equal(GameOutcome.None, engine.Outcome);
    }

    [Fact]
    public void ThreefoldRepetition_CanBeClaimed()
    {
        var engine = Engine.CreateFromFen("4k1n1/8/8/8/8/8/8/4K1N1 w - - 0 1");

        var shuffle = new[] { "g1f3", "g8f6", "f3g1", "f6g8" };

        // The starting position is reached after 4, 8 and 12 plies.
        for (var i = 0; i < 3; i++)
            foreach (var uci in shuffle)
                Assert.True(engine.TryMoveUci(uci).Success, $"Move '{uci}' should be legal.");

        Assert.Equal(GameStatus.Running, engine.Status);
        Assert.True(engine.CanClaimDraw);
        Assert.Equal(ClaimableDrawType.ThreefoldRepetition, engine.ClaimableDraw);
    }

    [Fact]
    public void FivefoldRepetition_EndsTheGameAutomatically()
    {
        var engine = Engine.CreateFromFen("4k1n1/8/8/8/8/8/8/4K1N1 w - - 0 1");

        var shuffle = new[] { "g1f3", "g8f6", "f3g1", "f6g8" };

        // The starting position is reached 5 times after 16 plies, which ends the game.
        for (var i = 0; i < 4; i++)
            foreach (var uci in shuffle)
                Assert.True(engine.TryMoveUci(uci).Success, $"Move '{uci}' should be legal.");

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.DrawFivefoldRepetition, engine.Outcome);
    }

    [Fact]
    public void FiftyMoveRule_CanBeClaimed()
    {
        var engine = Engine.CreateFromFen("5k2/8/8/8/8/8/8/4K2R w K - 99 60");

        Assert.True(engine.CanClaimDraw);
        Assert.Equal(ClaimableDrawType.FiftyMoveRule, engine.ClaimableDraw);

        var result = engine.TryMoveUci("h1f1");

        Assert.True(result.Success);
        Assert.True(engine.CanClaimDraw);
        Assert.Equal(ClaimableDrawType.FiftyMoveRule, engine.ClaimableDraw);
    }

    [Fact]
    public void SeventyFiveMoveRule_EndsTheGameAutomatically()
    {
        var engine = Engine.CreateFromFen("5k2/8/8/8/8/8/8/4K2R w K - 150 80");

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.DrawSeventyFiveMoveRule, engine.Outcome);
    }

    [Fact]
    public void ClaimDraw_EndsTheGame()
    {
        var engine = Engine.CreateFromFen("5k2/8/8/8/8/8/8/4K2R w K - 99 60");

        engine.ClaimDraw(ClaimableDrawType.FiftyMoveRule);

        Assert.Equal(GameStatus.Finished, engine.Status);
        Assert.Equal(GameOutcome.DrawFiftyMoveRule, engine.Outcome);
        Assert.False(engine.CanClaimDraw);
    }

    [Fact]
    public void ClaimDraw_WithTheWrongType_DoesNothing()
    {
        var engine = Engine.CreateFromFen("5k2/8/8/8/8/8/8/4K2R w K - 99 60");

        engine.ClaimDraw(ClaimableDrawType.ThreefoldRepetition);

        Assert.Equal(GameStatus.Running, engine.Status);
        Assert.Equal(GameOutcome.None, engine.Outcome);
    }

    [Fact]
    public void ClaimDraw_WithoutAClaimableDraw_DoesNothing()
    {
        var engine = Engine.CreateNewGame();

        engine.ClaimDraw(ClaimableDrawType.FiftyMoveRule);

        Assert.Equal(GameStatus.Running, engine.Status);
        Assert.Equal(GameOutcome.None, engine.Outcome);
    }

    [Fact]
    public void NoDraw_IsClaimableInTheStartingPosition()
    {
        var engine = Engine.CreateNewGame();

        Assert.False(engine.CanClaimDraw);
        Assert.Null(engine.ClaimableDraw);
    }
}
