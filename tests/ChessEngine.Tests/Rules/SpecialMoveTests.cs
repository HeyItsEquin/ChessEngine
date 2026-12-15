using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

/// <summary>
/// Tests for the special moves: castling, en passant and promotion.
/// </summary>
public class SpecialMoveTests
{
    [Fact]
    public void KingSideCastle_MovesTheRookAsWell()
    {
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        var result = engine.TryMoveUci("e1g1");

        Assert.True(result.Success);
        Assert.Equal(PieceType.King, engine.PieceAt(new Position(7, 1)).Type);
        Assert.Equal(PieceType.Rook, engine.PieceAt(new Position(6, 1)).Type);
        Assert.True(engine.PieceAt(new Position(5, 1)).IsNone);
        Assert.True(engine.PieceAt(new Position(8, 1)).IsNone);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(7, 1)).Color);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(6, 1)).Color);
    }

    [Fact]
    public void QueenSideCastle_MovesTheRookAsWell()
    {
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        var result = engine.TryMoveUci("e1c1");

        Assert.True(result.Success);
        Assert.Equal(PieceType.King, engine.PieceAt(new Position(3, 1)).Type);
        Assert.Equal(PieceType.Rook, engine.PieceAt(new Position(4, 1)).Type);
        Assert.True(engine.PieceAt(new Position(5, 1)).IsNone);
        Assert.True(engine.PieceAt(new Position(1, 1)).IsNone);
    }

    [Fact]
    public void Castle_RemovesBothCastlingRights()
    {
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        engine.TryMoveUci("e1g1");

        Assert.Equal("r3k2r/8/8/8/8/8/8/R4RK1 b kq - 1 1", engine.Fen);
    }

    [Fact]
    public void Castle_IsIllegalWhenTheKingIsInCheck()
    {
        var engine = Engine.CreateFromFen("4r2k/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        var result = engine.TryMoveUci("e1g1");

        Assert.False(result.Success);
        Assert.Equal(MoveError.IllegalMove, result.Reason);
    }

    [Fact]
    public void Castle_IsIllegalWhenTheTransitSquareIsAttacked()
    {
        // The rook on f8 attacks f1, the square the king has to cross.
        var engine = Engine.CreateFromFen("5r1k/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.False(engine.TryMoveUci("e1g1").Success);
        Assert.True(engine.TryMoveUci("e1c1").Success);
    }

    [Fact]
    public void Castle_IsIllegalWhenTheDestinationSquareIsAttacked()
    {
        // The rook on g8 attacks g1, the square the king ends up on.
        var engine = Engine.CreateFromFen("5r1k/8/8/8/8/8/8/R3K2R w KQ - 0 1");

        Assert.False(engine.TryMoveUci("e1g1").Success);
        Assert.True(engine.TryMoveUci("e1c1").Success);
    }

    [Fact]
    public void MovingTheKing_RemovesTheCastlingRights()
    {
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        engine.TryMoveUci("e1e2");

        Assert.Equal("r3k2r/8/8/8/8/8/4K3/R6R b kq - 1 1", engine.Fen);
    }

    [Fact]
    public void MovingTheRook_RemovesTheCastlingRight()
    {
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        engine.TryMoveUci("h1h2");

        Assert.Equal("r3k2r/8/8/8/8/8/7R/R3K3 b Qkq - 1 1", engine.Fen);
    }

    [Fact]
    public void CapturingTheRook_RemovesTheCastlingRight()
    {
        // Black captures the rook on h8, so black can no longer castle king side.
        var engine = Engine.CreateFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        engine.TryMoveUci("a1a8");

        Assert.Equal("R3k2r/8/8/8/8/8/8/4K2R b Kk - 0 1", engine.Fen);
    }

    [Fact]
    public void EnPassant_RemovesTheCapturedPawn()
    {
        var engine = Engine.CreateFromFen("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");

        var result = engine.TryMoveUci("e5d6");

        Assert.True(result.Success);
        Assert.Equal(MoveType.EnPassant, result.Applied!.Value.Type);
        Assert.True(engine.PieceAt(new Position(4, 5)).IsNone);
        Assert.Equal(PieceType.Pawn, engine.PieceAt(new Position(4, 6)).Type);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(4, 6)).Color);
    }

    [Fact]
    public void EnPassant_IsOnlyAvailableWhenTheTargetSquareIsSet()
    {
        var engine = Engine.CreateFromFen("4k3/8/8/3pP3/8/8/8/4K3 w - - 0 1");

        Assert.False(engine.TryMoveUci("e5d6").Success);
    }

    [Fact]
    public void EnPassant_ThatWouldExposeTheKingIsIllegal()
    {
        // Capturing on c6 removes the white pawn from d5, which exposes the white king
        // on a5 to the rook on h5.
        var engine = Engine.CreateFromFen("8/8/8/K1pP3r/8/8/8/7k w - c6 0 1");

        Assert.False(engine.TryMoveUci("d5c6").Success);
        Assert.DoesNotContain(engine.LegalMoves, m => m.Move.Uci == "d5c6");
    }

    [Fact]
    public void Promotion_OffersAllFourPieces()
    {
        var engine = Engine.CreateFromFen("8/P6k/8/8/8/8/8/K7 w - - 0 1");

        var promotions = engine.LegalMoves
            .Where(m => m.Move.From == new Position(1, 7))
            .Select(m => m.Move.Uci)
            .OrderBy(u => u, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(new[] { "a7a8b", "a7a8n", "a7a8q", "a7a8r" }, promotions);
    }

    [Theory]
    [InlineData("a7a8q", PieceType.Queen)]
    [InlineData("a7a8r", PieceType.Rook)]
    [InlineData("a7a8b", PieceType.Bishop)]
    [InlineData("a7a8n", PieceType.Knight)]
    public void Promotion_PlacesTheChosenPiece(string uci, PieceType expected)
    {
        var engine = Engine.CreateFromFen("8/P6k/8/8/8/8/8/K7 w - - 0 1");

        var result = engine.TryMoveUci(uci);

        Assert.True(result.Success);
        Assert.Equal(MoveType.Promotion, result.Applied!.Value.Type);
        Assert.Equal(expected, engine.PieceAt(new Position(1, 8)).Type);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(1, 8)).Color);
    }

    [Fact]
    public void Promotion_CanAlsoCapture()
    {
        // The black knight on a8 is captured by the promoting pawn on b7.
        var engine = Engine.CreateFromFen("n7/1P6/8/8/8/8/8/K6k w - - 0 1");

        var result = engine.TryMoveUci("b7a8r");

        Assert.True(result.Success);
        Assert.Equal(PieceType.Rook, engine.PieceAt(new Position(1, 8)).Type);
        Assert.Equal(PieceColor.White, engine.PieceAt(new Position(1, 8)).Color);
        Assert.Equal(PieceType.Knight, result.Applied!.Value.CapturedType);
        Assert.Equal(PieceColor.Black, result.Applied!.Value.CaptureColor);
    }

    [Fact]
    public void Promotion_WithoutAPromotionPieceIsReported()
    {
        var engine = Engine.CreateFromFen("8/P6k/8/8/8/8/8/K7 w - - 0 1");

        var result = engine.TryMoveUci("a7a8");

        Assert.False(result.Success);
        Assert.Equal(MoveError.MissingPromotion, result.Reason);
    }

    [Fact]
    public void HalfMoveClock_ResetsOnAPawnMove()
    {
        var engine = Engine.CreateNewGame();

        engine.TryMoveUci("e2e4");

        Assert.Contains(" 0 1", engine.Fen);
    }

    [Fact]
    public void HalfMoveClock_ResetsOnACapture()
    {
        var engine = Engine.CreateFromFen("rnbqkbnr/ppp1pppp/8/3p4/4P3/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2");

        engine.TryMoveUci("e4d5");

        Assert.Contains(" 0 2", engine.Fen);
    }

    [Fact]
    public void HalfMoveClock_IncreasesOnAQuietMove()
    {
        var engine = Engine.CreateNewGame();

        engine.TryMoveUci("g1f3");

        Assert.Contains(" 1 1", engine.Fen);
    }

    [Fact]
    public void FullMoveCounter_IncreasesAfterBlacksMove()
    {
        var engine = Engine.CreateNewGame();

        engine.TryMoveUci("e2e4");
        engine.TryMoveUci("e7e5");

        Assert.Equal(2, engine.FullMoveNumber);
        Assert.Contains(" 0 2", engine.Fen);
    }
}
