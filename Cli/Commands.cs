using System.ComponentModel.DataAnnotations;
using ChessEngine.Core;

namespace ChessEngine.Cli;

public class QuitCommand : Command
{
    public QuitCommand() : base("quit")
    {
        AddAliases("q","exit","e","x");
        AddOverload(0,Quit);
    }
    
    private CommandResult Quit(CommandContext context)
        => CommandResult.ShouldExit;
}

public class MoveCommand : Command
{
    public MoveCommand() : base("move")
    {
        AddAliases("m");
        AddOverload(1,MakeMove);
    }

    private CommandResult MakeMove(CommandContext context)
    {
        var moveStr = context.Arguments[0];
        Move move;
        try
        {
            move = Move.FromUCI(moveStr);
        } catch (UCIParseException e)
        {
            return CommandResult.Failure(e.Message);
        }
        
        if (!context.Game.InGame || !context.Game.Board.Initialized)
            return CommandResult.Failure("You are not currently in a game");

        var res = context.Game.Board.TryApplyMove(move,out var failReason);
        if (!res)
            return CommandResult.Failure(failReason ?? "");

        return CommandResult.Success();
    }
}

public static class CommandRegistry
{
    public static List<Command> CommandList { get; } =
    [
        new QuitCommand(),
        new MoveCommand()
    ];
    
    public static bool TryGetCommand(string command, out Command? c)
    {
        c = null;
        foreach (var cmd in CommandList)
        {
            if (cmd.IsInvokedBy(command))
            {
                c = cmd;
                return true;
            }
        }
        return false;
    }
}