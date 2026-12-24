using ChessEngine.Core;

namespace ChessEngine.Cli.Infrastructure;

public enum ResultType
{
    Success,
    Failure,
    ShouldExit,
    ShouldExitGame,
    StartGameBotWhite,
    StartGameBotBlack
}

public readonly record struct CommandResult(ResultType Result, string Message, Engine? NewEngine)
{
    public static CommandResult ShouldExit { get => new(ResultType.ShouldExit,string.Empty,null); }
    
    public static CommandResult ShouldExitGame { get => new(ResultType.ShouldExitGame,string.Empty,null); }

    public static CommandResult Success(string output = "", Engine? newEngine = null)
        => new(ResultType.Success, output, newEngine);
    
    public static CommandResult Failure(string reason = "")
        => new(ResultType.Failure,reason, null);
}
internal readonly record struct CommandInvocationContext(string Verb, List<string> Arguments, Engine? Game)
{
    public int Argc => Arguments.Count;
}
internal readonly record struct CommandContext(List<string> Arguments, Engine? Game);

public class Command
{
    public string Name { get; }
    public List<string> Aliases { get; } = [];
    
    internal Dictionary<int,Func<CommandContext,CommandResult>> Overloads = [];
    
    internal Func<CommandContext,CommandResult>? DefaultOverload;

    public Command(string name)
    {
        Name = name;
    }

    internal CommandResult Invoke(CommandInvocationContext ctx)
    {
        if (Overloads.Count == 0) throw new ArgumentException($"Command '{Name}' contains no overloads");

        if (!Overloads.ContainsKey(ctx.Argc))
            throw new ArgumentException($"Command '{Name}' contains no overload for {ctx.Argc} arguments");
        else
            return Overloads[ctx.Argc].Invoke(new() { Arguments = ctx.Arguments, Game = ctx.Game });
    }

    internal CommandResult Invoke(string verb, List<string> arguments, Engine? game)
        => Invoke(new() { Verb = verb, Arguments = arguments, Game = game });

    public bool IsInvokedBy(string verb)
        => verb == Name || Aliases.Contains(verb);

    public void AddAliases(params string[] aliases)
        => Aliases.AddRange(aliases);

    internal void AddOverload(int numArgs, Func<CommandContext,CommandResult> fn)
    {
        if (Overloads.ContainsKey(numArgs))
            throw new ArgumentException($"An overload already exists for command '{Name}' with argc {numArgs}");
        
        Overloads[numArgs] = fn;
    }
    
    internal void AddDefaultOverload(Func<CommandContext,CommandResult> fn)
        => DefaultOverload = fn;
}