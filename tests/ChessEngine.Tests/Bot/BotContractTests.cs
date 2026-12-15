using System.Diagnostics;
using ChessEngine.Core;
using ChessEngine.Tests.Support;

namespace ChessEngine.Tests.Bot;

/// <summary>
/// Contract tests every bot implementation has to pass.
/// </summary>
/// <remarks>
/// The tests are written against <see cref="IBotUnderTest"/> so that they work for the
/// reference bots shipped with the test suite as well as for the real bot implementation
/// in the ChessEngine.Bot project. See tests/README.md for how to plug a new bot in.
/// </remarks>
public class BotContractTests
{
    /// <summary>Maximum time a single decision may take before the test fails.</summary>
    private static readonly TimeSpan DecisionTimeout = TimeSpan.FromSeconds(5);

    public static IEnumerable<object[]> Bots()
    {
        foreach (var bot in BotRegistry.Bots())
            yield return new object[] { bot.Name, bot };
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void ChoosesALegalMove_InEveryReferencePosition(string name, IBotUnderTest bot)
    {
        foreach (var position in ReferenceCorpus.Positions)
        {
            if (position.Terminal) continue;

            var engine = Engine.CreateFromFen(position.Fen);
            var move = bot.ChooseMove(engine);

            Assert.NotNull(move);
            var legal = engine.LegalMoves.Select(m => m.Move.Uci).ToList();
            Assert.True(legal.Contains(move!.Value.Uci),
                $"{name} played the illegal move '{move.Value.Uci}' in position {position.Fen}. " +
                $"Legal moves: {string.Join(", ", legal)}");
        }
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void DoesNotPlayWhenThereIsNoLegalMove(string name, IBotUnderTest bot)
    {
        foreach (var position in ReferenceCorpus.Positions.Where(p => p.Terminal))
        {
            var engine = Engine.CreateFromFen(position.Fen);
            var move = bot.ChooseMove(engine);

            Assert.Null(move);
            Assert.True(engine.LegalMoves.Count == 0,
                $"{name} should not have been asked for a move in position {position.Fen}.");
        }
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void DoesNotThrow_InAnyReferencePosition(string name, IBotUnderTest bot)
    {
        foreach (var position in ReferenceCorpus.Positions)
        {
            var engine = Engine.CreateFromFen(position.Fen);
            var exception = Record.Exception(() => bot.ChooseMove(engine));

            Assert.Null(exception);
            Assert.True(exception is null,
                $"{name} threw {exception?.GetType().Name} in position {position.Fen}.");
        }
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void RespondsQuickly_InEveryReferencePosition(string name, IBotUnderTest bot)
    {
        foreach (var position in ReferenceCorpus.Positions)
        {
            var engine = Engine.CreateFromFen(position.Fen);
            var stopwatch = Stopwatch.StartNew();
            bot.ChooseMove(engine);
            stopwatch.Stop();

            Assert.True(stopwatch.Elapsed < DecisionTimeout,
                $"{name} needed {stopwatch.ElapsedMilliseconds}ms for a single decision in position {position.Fen}.");
        }
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void PlaysAPromotionWhenOnlyPromotionsAreAvailable(string name, IBotUnderTest bot)
    {
        var positions = ReferenceCorpus.Positions
            .Where(p => p.HasPromotion && p.LegalMoves.Count > 0)
            .Take(25);

        foreach (var position in positions)
        {
            var engine = Engine.CreateFromFen(position.Fen);
            var legal = engine.LegalMoves;
            var onlyPromotions = legal.All(m => m.Type == MoveType.Promotion);

            var move = bot.ChooseMove(engine);
            Assert.NotNull(move);

            if (!onlyPromotions) continue;

            Assert.True(onlyPromotions, $"{name} was asked to promote in position {position.Fen}.");

            Assert.NotEqual(PieceType.None, move!.Value.Promotion);
            Assert.Contains(legal, m => m.Move.Uci == move.Value.Uci);
        }
    }

    [Theory]
    [MemberData(nameof(Bots))]
    public void PlaysALegalGame_AgainstItself(string name, IBotUnderTest bot)
    {
        var white = BotRegistry.Bots().First();
        var engine = Engine.CreateNewGame();

        var moves = 0;
        while (engine.Status == GameStatus.Running && moves < 300)
        {
            var mover = engine.CurrentColor == PieceColor.White ? white : bot;
            var move = mover.ChooseMove(engine);

            Assert.NotNull(move);

            var result = engine.TryMove(move!.Value);
            Assert.True(result.Success, $"{name} produced the illegal move '{move.Value.Uci}'.");

            moves++;
        }

        Assert.True(moves > 0);
    }
}
