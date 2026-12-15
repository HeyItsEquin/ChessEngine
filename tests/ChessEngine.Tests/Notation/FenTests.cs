using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Notation;

public class FenTests
{
    private const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    [Fact]
    public void StartFen_RoundTrips()
    {
        var engine = Engine.CreateFromFen(StartFen);

        Assert.Equal(StartFen, engine.Fen);
        Assert.Equal(PieceColor.White, engine.CurrentColor);
    }

    [Fact]
    public void NewGame_StartsFromTheInitialPosition()
    {
        var engine = Engine.CreateNewGame();

        Assert.Equal(StartFen, engine.Fen);
        Assert.Equal(GameStatus.Running, engine.Status);
        Assert.Equal(GameOutcome.None, engine.Outcome);
        Assert.Equal(PieceColor.White, engine.CurrentColor);
        Assert.Equal(1, engine.FullMoveNumber);
    }

    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void ReferencePositions_RoundTrip(string fen)
    {
        var engine = Engine.CreateFromFen(fen);

        Assert.Equal(fen, engine.Fen);
    }

    [Theory]
    [InlineData("")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1 extra")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP w KQkq - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR x KQkq - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkqX - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq e9 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - x 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - -1 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 -1")]
    [InlineData("8/8/8/8/8/8/8/4K2R w K - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1x")]
    public void InvalidFen_ThrowsAFenParseException(string fen)
    {
        Assert.Throws<FenParseException>(() => Engine.CreateFromFen(fen));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a fen at all")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq -")]
    public void TryCreateFromFen_ReturnsFalseForInvalidFen(string fen)
    {
        Assert.False(Engine.TryCreateFromFen(fen, out var engine));
        Assert.Null(engine);
    }

    [Fact]
    public void TryCreateFromFen_ReturnsTrueForValidFen()
    {
        Assert.True(Engine.TryCreateFromFen(StartFen, out var engine));
        Assert.NotNull(engine);
    }

    [Fact]
    public void CastlingRights_AreDroppedWhenTheRookIsMissing()
    {
        // The rook on h1 is not on the board, so the "K" right cannot be honoured.
        var engine = Engine.CreateFromFen("4k3/8/8/8/8/8/8/4K3 w K - 0 1");

        Assert.Equal("4k3/8/8/8/8/8/8/4K3 w - - 0 1", engine.Fen);
    }

    [Fact]
    public void CastlingRights_AreDroppedWhenTheKingIsNotOnItsHomeSquare()
    {
        // The white king stands on d1, so it cannot castle and the declared rights are dropped.
        var engine = Engine.CreateFromFen("4k3/8/8/8/8/8/8/3K3R w KQ - 0 1");

        Assert.Equal("4k3/8/8/8/8/8/8/3K3R w - - 0 1", engine.Fen);
    }

    [Fact]
    public void EnPassantSquare_IsOnlyKeptWhenACaptureIsActuallyPossible()
    {
        // White played e2-e4 but no black pawn can capture en passant.
        var engine = Engine.CreateFromFen("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1");

        Assert.Equal("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1", engine.Fen);
    }

    [Fact]
    public void EnPassantSquare_IsKeptWhenACaptureIsPossible()
    {
        // White played d2-d4 and the black pawn on c4 can capture en passant.
        var engine = Engine.CreateFromFen("4k3/8/8/8/2pP4/8/8/4K3 b - d3 0 1");

        Assert.Equal("4k3/8/8/8/2pP4/8/8/4K3 b - d3 0 1", engine.Fen);
    }

    [Fact]
    public void EnPassantSquare_IsDroppedWhenTheCaptureWouldExposeTheKing()
    {
        // Capturing en passant on c6 would remove the white pawn from d5 and expose the
        // white king on a5 to the rook on h5, so the en passant square is not published.
        var engine = Engine.CreateFromFen("8/8/8/K1pP3r/8/8/8/7k w - c6 0 1");

        Assert.Equal("8/8/8/K1pP3r/8/8/8/7k w - - 0 1", engine.Fen);
    }

    [Fact]
    public void FullMoveCounter_IsParsed()
    {
        var engine = Engine.CreateFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 42");

        Assert.Equal(42, engine.FullMoveNumber);
    }

    [Fact]
    public void HalfMoveCounter_IsParsed()
    {
        var engine = Engine.CreateFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 17 42");

        Assert.Contains(" 17 42", engine.Fen);
    }
}
