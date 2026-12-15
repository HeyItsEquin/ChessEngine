using ChessEngine.Core;

namespace ChessEngine.Tests.Core;

public class PositionTests
{
    [Theory]
    [InlineData("a1", 1, 1)]
    [InlineData("b2", 2, 2)]
    [InlineData("e4", 5, 4)]
    [InlineData("h8", 8, 8)]
    public void FromUci_ParsesValidSquares(string uci, int x, int y)
    {
        var position = Position.FromUCI(uci);

        Assert.NotNull(position);
        Assert.Equal(new Position(x, y), position.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("a1b")]
    [InlineData("a9")]
    [InlineData("i1")]
    [InlineData("a0")]
    [InlineData("A1")]
    [InlineData("1a")]
    [InlineData("aa")]
    public void FromUci_ReturnsNullForInvalidSquares(string uci)
    {
        Assert.Null(Position.FromUCI(uci));
    }

    [Theory]
    [InlineData(1, 1, "a1")]
    [InlineData(5, 3, "e3")]
    [InlineData(8, 8, "h8")]
    [InlineData(4, 7, "d7")]
    public void ToString_UsesAlgebraicNotation(int x, int y, string expected)
    {
        Assert.Equal(expected, new Position(x, y).ToString());
    }

    [Fact]
    public void ToString_OfOffBoardSquare_IsPlaceholder()
    {
        Assert.Equal("??", new Position(0, 0).ToString());
        Assert.Equal("??", new Position(9, 4).ToString());
    }

    [Fact]
    public void Index_RoundTripsForEverySquare()
    {
        for (var y = 1; y <= 8; y++)
        for (var x = 1; x <= 8; x++)
        {
            var position = new Position(x, y);
            Assert.Equal(position, Position.FromIndex(position.ToIndex()));
        }
    }

    [Fact]
    public void ToIndex_MapsRankOneToZero()
    {
        Assert.Equal(0, new Position(1, 1).ToIndex());
        Assert.Equal(7, new Position(8, 1).ToIndex());
        Assert.Equal(8, new Position(1, 2).ToIndex());
        Assert.Equal(63, new Position(8, 8).ToIndex());
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(8, 8, true)]
    [InlineData(0, 1, false)]
    [InlineData(9, 1, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 9, false)]
    [InlineData(-1, -1, false)]
    public void IsOnBoard_OnlyAcceptsRealSquares(int x, int y, bool expected)
    {
        Assert.Equal(expected, new Position(x, y).IsOnBoard);
    }

    [Fact]
    public void Offset_MovesRelativeToTheSquare()
    {
        var position = new Position(4, 4);

        Assert.Equal(new Position(5, 6), position.Offset(1, 2));
        Assert.Equal(new Position(3, 3), position.Offset(-1, -1));
    }

    [Fact]
    public void IsLightSquare_FollowsTheStandardCheckerboard()
    {
        // a1 is a dark square, h1 is a light square.
        Assert.False(new Position(1, 1).IsLightSquare());
        Assert.True(new Position(2, 1).IsLightSquare());
        Assert.True(new Position(8, 1).IsLightSquare());
        Assert.False(new Position(8, 8).IsLightSquare());
    }

    [Fact]
    public void Equality_IsValueBased()
    {
        Assert.Equal(new Position(3, 3), new Position(3, 3));
        Assert.NotEqual(new Position(3, 3), new Position(3, 4));
    }
}
