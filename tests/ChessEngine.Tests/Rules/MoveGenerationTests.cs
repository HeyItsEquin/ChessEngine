using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Rules;

public class MoveGenerationTests
{
    [Theory]
    [MemberData(nameof(CorpusData.LegalMoveSets), MemberType = typeof(CorpusData))]
    public void LegalMoves_MatchTheReferenceImplementation(string fen, string expectedMoves)
    {
        var engine = Engine.CreateFromFen(fen);
        var expected = expectedMoves.Length == 0
            ? Array.Empty<string>()
            : expectedMoves.Split(',');

        ChessAssert.LegalMovesEqual(engine, expected);
    }

    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void NoLegalMove_LeavesTheOwnKingInCheck(string fen)
    {
        var board = Fen.Parse(fen);
        var color = board.SideToMove;

        foreach (var move in MoveGeneration.GenerateLegalMoves(board, color))
        {
            var copy = board.Clone();
            copy.ApplyMove(move);

            Assert.False(MoveGeneration.IsInCheck(copy, color),
                $"Move '{move.Move.Uci}' leaves the {color.GetName()} king in check in position {fen}.");
        }
    }

    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void LegalMoves_NeverCaptureTheKing(string fen)
    {
        var board = Fen.Parse(fen);

        foreach (var move in MoveGeneration.GenerateLegalMoves(board, board.SideToMove))
            Assert.NotEqual(PieceType.King, move.CapturedType);
    }

    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void LegalMoves_AlwaysBelongToTheSideToMove(string fen)
    {
        var board = Fen.Parse(fen);

        foreach (var move in MoveGeneration.GenerateLegalMoves(board, board.SideToMove))
        {
            Assert.Equal(board.SideToMove, move.PieceColor);
            Assert.Equal(board.SideToMove, board.PieceAt(move.From).Color);
        }
    }

    [Theory]
    [MemberData(nameof(CorpusData.Fens), MemberType = typeof(CorpusData))]
    public void LegalMoves_AreStableAcrossCalls(string fen)
    {
        var engine = Engine.CreateFromFen(fen);

        var first = engine.LegalMoves.Select(m => m.Move.Uci).OrderBy(u => u).ToList();
        var second = engine.LegalMoves.Select(m => m.Move.Uci).OrderBy(u => u).ToList();

        Assert.Equal(first, second);
    }

    [Fact]
    public void InitialPosition_HasTwentyLegalMoves()
    {
        var engine = Engine.CreateNewGame();

        Assert.Equal(20, engine.LegalMoves.Count);
    }

    [Fact]
    public void PinnedPiece_CannotLeaveThePin()
    {
        // The knight on e2 is pinned by the rook on e8.
        var engine = Engine.CreateFromFen("4r2k/8/8/8/8/8/4N3/4K3 w - - 0 1");

        var knightMoves = engine.LegalMoves
            .Where(m => m.Move.From == new Position(5, 2))
            .Select(m => m.Move.Uci)
            .ToList();

        Assert.Empty(knightMoves);
    }

    [Fact]
    public void PieceInCheck_MustResolveTheCheck()
    {
        // The white king on e1 is in check from the rook on e8.
        var engine = Engine.CreateFromFen("4r2k/8/8/8/8/8/8/4K3 w - - 0 1");

        var kingMoves = engine.LegalMoves
            .Where(m => m.Move.From == new Position(5, 1))
            .Select(m => m.Move.Uci)
            .ToList();

        Assert.NotEmpty(kingMoves);
        Assert.All(kingMoves, uci => Assert.DoesNotContain("e1e8", uci));
    }

    [Fact]
    public void LegalTargets_ReturnsDistinctSquares()
    {
        var engine = Engine.CreateNewGame();

        var targets = engine.LegalTargets(new Position(2, 1));

        Assert.Equal(new[] { "a3", "c3" }.OrderBy(t => t), targets.Select(t => t.ToString()).OrderBy(t => t));
        Assert.Equal(targets.Count, targets.Distinct().Count());
    }

    [Fact]
    public void LegalTargets_OfAnEmptySquareIsEmpty()
    {
        var engine = Engine.CreateNewGame();

        Assert.Empty(engine.LegalTargets(new Position(4, 4)));
    }
}
