using ChessEngine.Core;

namespace ChessEngine.Cli.Infrastructure;

public enum ResultType
{
    Success,
    Failure,
    ShouldExit
}

public readonly record struct CommandResult(ResultType Result, string Message)
{
    public static CommandResult ShouldExit { get => new(ResultType.ShouldExit,string.Empty); }

    public static CommandResult Success(string output = "")
        => new(ResultType.Success, output);
    
    public static CommandResult Failure(string reason = "")
        => new(ResultType.Failure,reason);
}
public readonly record struct CommandInvocationContext(string Verb, List<string> Arguments, Game Game)
{
    public int Argc => Arguments.Count;
}
public readonly record struct CommandContext(List<string> Arguments, Game Game);

public class Command
{
    public string Name { get; }
    public List<string> Aliases { get; } = [];
    
    public Dictionary<int,Func<CommandContext,CommandResult>> Overloads = [];
    
    public Func<CommandContext,CommandResult>? DefaultOverload;

    public Command(string name)
    {
        Name = name;
    }

    public CommandResult Invoke(CommandInvocationContext ctx)
    {
        if (Overloads.Count == 0) throw new ArgumentException($"Command '{Name}' contains no overloads");

        if (!Overloads.ContainsKey(ctx.Argc))
            throw new ArgumentException($"Command '{Name}' contains no overload for {ctx.Argc} arguments");
        else
            return Overloads[ctx.Argc].Invoke(new() { Arguments = ctx.Arguments, Game = ctx.Game });
    }

    public CommandResult Invoke(string verb, List<string> arguments, Game game)
        => Invoke(new() { Verb = verb, Arguments = arguments, Game = game });

    public bool IsInvokedBy(string verb)
        => verb == Name || Aliases.Contains(verb);

    public void AddAliases(params string[] aliases)
        => Aliases.AddRange(aliases);

    public void AddOverload(int numArgs, Func<CommandContext,CommandResult> fn)
    {
        if (Overloads.ContainsKey(numArgs))
            throw new ArgumentException($"An overload already exists for command '{Name}' with argc {numArgs}");
        
        Overloads[numArgs] = fn;
    }
    
    public void AddDefaultOverload(Func<CommandContext,CommandResult> fn)
        => DefaultOverload = fn;
}