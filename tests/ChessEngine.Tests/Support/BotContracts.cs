using System.Reflection;
using ChessEngine.Bot;
using ChessEngine.Core;

namespace ChessEngine.Tests.Support;

/// <summary>
/// The contract every bot implementation has to fulfil.
/// </summary>
/// <remarks>
/// This interface lives in the test project on purpose: it keeps the engine free of
/// bot specific abstractions and it lets the bot contract tests be written before the
/// bot itself exists. Implementations can either be written directly against this
/// interface or be adapted from the real bot class (see <see cref="ReflectiveBotAdapter"/>).
/// </remarks>
public interface IBotUnderTest
{
    /// <summary>Name used in the test output.</summary>
    string Name { get; }

    /// <summary>
    /// False when the bot does not exist (yet). Unimplemented bots are skipped instead of failing.
    /// </summary>
    bool IsImplemented { get; }

    /// <summary>
    /// Chooses a move for the side that is to move.
    /// </summary>
    /// <param name="engine">The engine holding the current position.</param>
    /// <returns>The chosen move, or null when no move should be played.</returns>
    Move? ChooseMove(Engine engine);
}

public sealed class BotImplement : IBotUnderTest
{
    public string Name { get; } = "Chess Bot";
    public bool IsImplemented { get; } = true;

    public Move? ChooseMove(Engine engine)
    {
        ChessBot b = new(engine.CurrentColor,engine);
        try { return b.ChooseBest(); }
        catch (InvalidOperationException) { return null; }
    }
}

/// <summary>
/// A bot that always plays the first legal move it finds.
/// Used as a sanity baseline for the bot contract tests.
/// </summary>
public sealed class FirstLegalMoveBot : IBotUnderTest
{
    public string Name => "FirstLegalMoveBot";
    public bool IsImplemented => true;

    public Move? ChooseMove(Engine engine)
    {
        var moves = engine.LegalMoves;
        if (moves.Count == 0) return null;
        return moves[0].Move;
    }
}

/// <summary>
/// A bot that plays a pseudo random legal move. The seed can be fixed so runs stay reproducible.
/// </summary>
public sealed class RandomBot : IBotUnderTest
{
    private readonly Random _random;

    public RandomBot(int seed = 1234) => _random = new Random(seed);

    public string Name => "RandomBot";
    public bool IsImplemented => true;

    public Move? ChooseMove(Engine engine)
    {
        var moves = engine.LegalMoves;
        if (moves.Count == 0) return null;
        return moves[_random.Next(moves.Count)].Move;
    }
}

/// <summary>
/// A bot that prefers capturing moves and otherwise plays the first legal move.
/// </summary>
public sealed class CaptureGreedyBot : IBotUnderTest
{
    public string Name => "CaptureGreedyBot";
    public bool IsImplemented => true;

    public Move? ChooseMove(Engine engine)
    {
        var moves = engine.LegalMoves;
        if (moves.Count == 0) return null;

        var capture = moves
            .Where(m => m.CapturedType != PieceType.None)
            .OrderBy(m => m.Move.Uci, StringComparer.Ordinal)
            .FirstOrDefault();

        return capture == default ? moves[0].Move : capture.Move;
    }
}

/// <summary>
/// Adapts an arbitrary bot implementation to <see cref="IBotUnderTest"/> using reflection.
/// </summary>
/// <remarks>
/// The bot project currently only contains a placeholder class, so the adapter looks for a
/// method that returns a move and accepts either the engine or the list of legal moves:
/// <list type="bullet">
/// <item>Move ChooseMove(Engine engine)</item>
/// <item>Move ChooseMove(IReadOnlyList&lt;MoveInfo&gt; moves)</item>
/// <item>MoveInfo ChooseMove(Engine engine)</item>
/// <item>string ChooseMove(Engine engine) (UCI notation)</item>
/// </list>
/// As soon as the real bot is written, either implement <see cref="IBotUnderTest"/> on it
/// directly or extend the discovery logic below. The adapter reports
/// <see cref="IsImplemented"/> = false when nothing suitable is found, so the bot contract
/// tests are skipped instead of failing.
/// </remarks>
public sealed class ReflectiveBotAdapter : IBotUnderTest
{
    private readonly object? _instance;
    private readonly MethodInfo? _method;

    public ReflectiveBotAdapter(Type botType, object? instance = null)
    {
        Name = botType.Name;

        var candidates = botType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Where(m => !m.IsSpecialName)
            .Where(m => m.Name.Contains("move", StringComparison.OrdinalIgnoreCase))
            .Where(m => IsSupportedReturnType(m.ReturnType))
            .Where(m => m.GetParameters().Length <= 2)
            .OrderBy(m => m.GetParameters().Length)
            .ToList();

        if (candidates.Count == 0) return;

        _method = candidates[0];
        _instance = instance ?? (_method.IsStatic
            ? null
            : Activator.CreateInstance(botType));
    }

    public string Name { get; }
    public bool IsImplemented => _method is not null;

    public Move? ChooseMove(Engine engine)
    {
        if (_method is null) return null;

        var args = BuildArguments(_method, engine);
        var result = _method.Invoke(_instance, args);

        return ToMove(result);
    }

    private static object?[] BuildArguments(MethodInfo method, Engine engine)
    {
        var parameters = method.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var type = parameters[i].ParameterType;
            args[i] = type == typeof(Engine)
                ? engine
                : typeof(IEnumerable<MoveInfo>).IsAssignableFrom(type)
                    ? engine.LegalMoves
                    : null;
        }

        return args;
    }

    private static bool IsSupportedReturnType(Type type)
    {
        if (type == typeof(Move) || type == typeof(Move?)) return true;
        if (type == typeof(MoveInfo) || type == typeof(MoveInfo?)) return true;
        if (type == typeof(string)) return true;
        if (type == typeof(IEnumerable<Move>)) return true;
        return false;
    }

    private static Move? ToMove(object? result)
    {
        switch (result)
        {
            case Move move:
                return move;
            case MoveInfo info:
                return info.Move;
            case string uci:
                try { return Move.FromUCI(uci); }
                catch (UCIParseException) { return null; }
            case IEnumerable<Move> moves:
                return moves.FirstOrDefault();
            default:
                return null;
        }
    }
}

/// <summary>
/// Central place where all bots that should be exercised by the bot contract tests are listed.
/// </summary>
public static class BotRegistry
{
    /// <summary>
    /// The bots that are always tested: the reference bots plus the real bot when it exists.
    /// </summary>
    public static IReadOnlyList<IBotUnderTest> Bots()
    {
        var bots = new List<IBotUnderTest>
        {
            new FirstLegalMoveBot(),
            new CaptureGreedyBot(),
            new RandomBot(),
            new BotImplement()
        };

        foreach (var candidate in RealBotCandidates())
        {
            var adapter = new ReflectiveBotAdapter(candidate);
            if (adapter.IsImplemented) bots.Add(adapter);
        }

        return bots;
    }

    /// <summary>
    /// Looks for the bot type in the ChessEngine.Bot assembly.
    /// </summary>
    public static IEnumerable<Type> RealBotCandidates()
    {
        var assembly = typeof(BotRegistry).Assembly
            .GetReferencedAssemblies()
            .Select(name => Assembly.Load(name))
            .FirstOrDefault(a => a.GetName().Name == "ChessEngine.Bot");

        if (assembly is null) yield break;

        foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract))
            yield return type;
    }
}
