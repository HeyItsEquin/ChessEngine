using ChessEngine.Core;

namespace ChessEngine.Tests.Core;

public class MoveTests
{
    [Theory]
    [InlineData("e2e4", 5, 2, 5, 4, PieceType.None)]
    [InlineData("e7e8q", 5, 7, 5, 8, PieceType.Queen)]
    [InlineData("e7e8Q", 5, 7, 5, 8, PieceType.Queen)]
    [InlineData("a7a8r", 1, 7, 1, 8, PieceType.Rook)]
    [InlineData("a7a8b", 1, 7, 1, 8, PieceType.Bishop)]
    [InlineData("a7a8n", 1, 7, 1, 8, PieceType.Knight)]
    [InlineData("h1g1", 8, 1, 7, 1, PieceType.None)]
    public void FromUci_ParsesValidMoves(string uci, int fromX, int fromY, int toX, int toY, PieceType promotion)
    {
        var move = Move.FromUCI(uci);

        Assert.Equal(new Position(fromX, fromY), move.From);
        Assert.Equal(new Position(toX, toY), move.To);
        Assert.Equal(promotion, move.Promotion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("e2")]
    [InlineData("e2e")]
    [InlineData("e2e4qq")]
    [InlineData("e2e4x")]
    [InlineData("z2z4")]
    [InlineData("e2e9")]
    [InlineData("e9e4")]
    [InlineData("!!")]
    public void FromUci_ThrowsForInvalidMoves(string uci)
    {
        Assert.Throws<UCIParseException>(() => Move.FromUCI(uci));
    }

    [Theory]
    [InlineData("e2e4", true)]
    [InlineData("e7e8q", true)]
    [InlineData("e2e4q", true)]
    [InlineData("", false)]
    [InlineData("e2e4qq", false)]
    [InlineData("e2e9", false)]
    [InlineData("z2z4", false)]
    public void IsUci_MatchesTheParser(string uci, bool expected)
    {
        Assert.Equal(expected, Move.IsUCI(uci));
    }

    [Theory]
    [InlineData("e2e4")]
    [InlineData("e7e8q")]
    [InlineData("a1b2")]
    [InlineData("h1g1")]
    public void Uci_RoundTripsThroughTheParser(string uci)
    {
        Assert.Equal(uci, Move.FromUCI(uci).Uci);
    }

    [Fact]
    public void Uci_OfAPromotionUsesLowerCaseLetters()
    {
        Assert.Equal("e7e8q", new Move { From = new Position(5, 7), To = new Position(5, 8), Promotion = PieceType.Queen }.Uci);
        Assert.Equal("e7e8n", new Move { From = new Position(5, 7), To = new Position(5, 8), Promotion = PieceType.Knight }.Uci);
        Assert.Equal("e2e4", new Move { From = new Position(5, 2), To = new Position(5, 4) }.Uci);
    }

    [Fact]
    public void Equality_IsValueBased()
    {
        var a = new Move { From = new Position(1, 1), To = new Position(2, 2) };
        var b = new Move { From = new Position(1, 1), To = new Position(2, 2) };
        var c = new Move { From = new Position(1, 1), To = new Position(2, 3) };

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }
}
