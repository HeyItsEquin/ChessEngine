using ChessEngine.Core;

namespace ChessEngine.Tests.Core;

public class PieceTests
{
    [Theory]
    [InlineData(PieceType.Pawn, PieceColor.White, "P")]
    [InlineData(PieceType.Pawn, PieceColor.Black, "p")]
    [InlineData(PieceType.Knight, PieceColor.White, "N")]
    [InlineData(PieceType.Knight, PieceColor.Black, "n")]
    [InlineData(PieceType.Bishop, PieceColor.White, "B")]
    [InlineData(PieceType.Bishop, PieceColor.Black, "b")]
    [InlineData(PieceType.Rook, PieceColor.White, "R")]
    [InlineData(PieceType.Rook, PieceColor.Black, "r")]
    [InlineData(PieceType.Queen, PieceColor.White, "Q")]
    [InlineData(PieceType.Queen, PieceColor.Black, "q")]
    [InlineData(PieceType.King, PieceColor.White, "K")]
    [InlineData(PieceType.King, PieceColor.Black, "k")]
    public void FenIndicator_MatchesThePiece(PieceType type, PieceColor color, string expected)
    {
        Assert.Equal(expected, new Piece(type, color).FenIndicator);
    }

    [Theory]
    [InlineData("P", PieceType.Pawn, PieceColor.White)]
    [InlineData("n", PieceType.Knight, PieceColor.Black)]
    [InlineData("B", PieceType.Bishop, PieceColor.White)]
    [InlineData("r", PieceType.Rook, PieceColor.Black)]
    [InlineData("Q", PieceType.Queen, PieceColor.White)]
    [InlineData("k", PieceType.King, PieceColor.Black)]
    public void FromIndicator_RoundTripsTheFenIndicator(string indicator, PieceType type, PieceColor color)
    {
        var piece = Piece.FromIndicator(indicator);

        Assert.Equal(type, piece.Type);
        Assert.Equal(color, piece.Color);
        Assert.Equal(indicator, piece.FenIndicator);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("")]
    [InlineData("1")]
    public void FromIndicator_ReturnsEmptyPieceForUnknownIndicators(string indicator)
    {
        Assert.True(Piece.FromIndicator(indicator).IsNone);
    }

    [Theory]
    [InlineData("q", PieceType.Queen)]
    [InlineData("Q", PieceType.Queen)]
    [InlineData("r", PieceType.Rook)]
    [InlineData("b", PieceType.Bishop)]
    [InlineData("n", PieceType.Knight)]
    [InlineData("x", PieceType.None)]
    [InlineData("", PieceType.None)]
    public void TypeFromPromotionIndicator_MapsTheLetter(string indicator, PieceType expected)
    {
        Assert.Equal(expected, Piece.TypeFromPromotionIndicator(indicator));
    }
}
