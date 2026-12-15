using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Api;

public class EngineTests
{
    [Fact]
    public void MoveApplied_EventFiresWithTheAppliedMove()
    {
        var engine = Engine.CreateNewGame();
        MoveInfo? applied = null;
        engine.MoveApplied += move => applied = move;

        engine.TryMoveUci("e2e4");

        Assert.NotNull(applied);
        Assert.Equal("e2e4", applied!.Value.Move.Uci);
        Assert.Equal(PieceType.Pawn, applied.Value.PieceType);
        Assert.Equal(PieceColor.White, applied.Value.PieceColor);
        Assert.Equal(MoveType.DoublePawnPush, applied.Value.Type);
    }

    [Fact]
    public void MoveApplied_EventDoesNotFireForIllegalMoves()
    {
        var engine = Engine.CreateNewGame();
        var fired = false;
        engine.MoveApplied += _ => fired = true;

        engine.TryMoveUci("e2e5");

        Assert.False(fired);
    }

    [Fact]
    public void GameEnded_EventFiresOnCheckmate()
    {
        GameOutcome? endedOutcome = null;
        PieceColor? endedWinner = null;

        // The position above is already checkmate, so creating the engine ends the game.
        var engine = Engine.CreateFromFen("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3");
        engine.GameEnded += (outcome, winner) =>
        {
            endedOutcome = outcome;
            endedWinner = winner;
        };

        Assert.Equal(GameOutcome.Checkmate, engine.Outcome);
        Assert.Equal(PieceColor.Black, engine.Winner);
    }

    [Fact]
    public void GameEnded_EventFiresWhenTheLastMoveDeliversCheckmate()
    {
        // Black plays Qh4#, which is mate.
        var engine = Engine.CreateFromFen("rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq - 0 2");
        GameOutcome? endedOutcome = null;
        engine.GameEnded += (outcome, _) => endedOutcome = outcome;

        engine.TryMoveUci("d8h4");

        Assert.Equal(GameOutcome.Checkmate, endedOutcome);
        Assert.Equal(GameOutcome.Checkmate, engine.Outcome);
        Assert.Equal(PieceColor.Black, engine.Winner);
        Assert.Equal(GameStatus.Finished, engine.Status);
    }

    [Fact]
    public void TryMoveUci_WithAnInvalidString_ReportsInvalidUci()
    {
        var engine = Engine.CreateNewGame();

        var result = engine.TryMoveUci("nonsense");

        Assert.False(result.Success);
        Assert.Equal(MoveError.InvalidUci, result.Reason);
        Assert.Null(result.Applied);
    }

    [Fact]
    public void TryMoveUci_WithAnIllegalMove_ReportsIllegalMove()
    {
        var engine = Engine.CreateNewGame();

        var result = engine.TryMoveUci("e2e5");

        Assert.False(result.Success);
        Assert.Equal(MoveError.IllegalMove, result.Reason);
    }

    [Fact]
    public void TryMove_KeepsTheBoardUnchangedWhenTheMoveIsIllegal()
    {
        var engine = Engine.CreateNewGame();
        var before = engine.Fen;

        engine.TryMoveUci("e2e5");

        Assert.Equal(before, engine.Fen);
        Assert.Equal(PieceColor.White, engine.CurrentColor);
    }

    [Fact]
    public void TryMove_WithPositions_WorksLikeTheUciOverload()
    {
        var engine = Engine.CreateNewGame();

        var result = engine.TryMove(new Position(5, 2), new Position(5, 4));

        Assert.True(result.Success);
        Assert.Equal("e2e4", result.Applied!.Value.Move.Uci);
    }

    [Fact]
    public void TryMove_WithAPromotion_Works()
    {
        var engine = Engine.CreateFromFen("8/P6k/8/8/8/8/8/K7 w - - 0 1");

        var result = engine.TryMove(new Position(1, 7), new Position(1, 8), PieceType.Queen);

        Assert.True(result.Success);
        Assert.Equal(PieceType.Queen, engine.PieceAt(new Position(1, 8)).Type);
    }

    [Fact]
    public void CurrentColor_AlternatesAfterEveryMove()
    {
        var engine = Engine.CreateNewGame();

        Assert.Equal(PieceColor.White, engine.CurrentColor);
        engine.TryMoveUci("e2e4");
        Assert.Equal(PieceColor.Black, engine.CurrentColor);
        engine.TryMoveUci("e7e5");
        Assert.Equal(PieceColor.White, engine.CurrentColor);
    }

    [Fact]
    public void MoveOutcome_CanBeUsedAsABoolean()
    {
        var engine = Engine.CreateNewGame();

        MoveOutcome success = engine.TryMoveUci("e2e4");
        MoveOutcome failure = engine.TryMoveUci("e2e5");

        Assert.True(success);
        Assert.False(failure);
    }

    [Fact]
    public void LegalMoves_AreEmptyAfterCheckmate()
    {
        var engine = Engine.CreateFromFen("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3");

        Assert.Empty(engine.LegalMoves);
    }

    [Fact]
    public void PieceAt_ReturnsThePieceOnTheSquare()
    {
        var engine = Engine.CreateNewGame();

        Assert.Equal(PieceType.Rook, engine.PieceAt(new Position(1, 1)).Type);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(1, 1)).Color);
        Assert.True(engine.PieceAt(new Position(4, 4)).IsNone);
    }

    [Fact]
    public void Describe_ProducesReadableStrings()
    {
        Assert.Equal("None", MoveError.None.Describe());
        Assert.Equal("Illegal Move", MoveError.IllegalMove.Describe());
        Assert.Equal("Invalid UCI string", MoveError.InvalidUci.Describe());
        Assert.Equal("Missing promotion specifier", MoveError.MissingPromotion.Describe());
        Assert.Equal("Game not running", MoveError.GameNotRunning.Describe());

        Assert.Equal("None", GameOutcome.None.Describe());
        Assert.Equal("Checkmate", GameOutcome.Checkmate.Describe());
        Assert.Equal("Stalemate", GameOutcome.Stalemate.Describe());
        Assert.Equal("Insufficient Material", GameOutcome.DrawInsufficientMaterial.Describe());
        Assert.Equal("Threefold Repetition", GameOutcome.DrawThreefoldRepetition.Describe());
        Assert.Equal("Fivefold Repetition", GameOutcome.DrawFivefoldRepetition.Describe());
        Assert.Equal("Fifty move rule", GameOutcome.DrawFiftyMoveRule.Describe());
        Assert.Equal("Seventy-five move rule", GameOutcome.DrawSeventyFiveMoveRule.Describe());
    }

    [Fact]
    public void ColorExtensions_BehaveAsExpected()
    {
        Assert.Equal("White", PieceColor.White.GetName());
        Assert.Equal("Black", PieceColor.Black.GetName());
        Assert.Equal(PieceColor.Black, PieceColor.White.Other());
        Assert.Equal(PieceColor.White, PieceColor.Black.Other());
        Assert.Equal(2, PieceColor.White.HomeRank(PieceType.Pawn));
        Assert.Equal(7, PieceColor.Black.HomeRank(PieceType.Pawn));
        Assert.Equal(1, PieceColor.White.HomeRank(PieceType.King));
        Assert.Equal(8, PieceColor.Black.HomeRank(PieceType.King));
    }
}
