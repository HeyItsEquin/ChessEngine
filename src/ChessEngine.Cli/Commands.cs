using ChessEngine.Cli.Infrastructure;
using ChessEngine.Core;
using ChessEngine.Core.Pieces;

namespace ChessEngine.Cli;

public class QuitCommand : Command
{
    public QuitCommand() : base("quit")
    {
        AddAliases("q","exit","e","x");
        AddOverload(0,Quit);
        AddOverload(1,QuitGame);
    }
    
    private CommandResult QuitGame(CommandContext context)
    {
        if (context.Arguments[0].ToLowerInvariant() != "game")
            return CommandResult.Failure("Argument 1 must be 'game'");

        if (!context.Game.InGame)
            return CommandResult.Failure("There is no running game");
        
        context.Game.EndGame();
        return CommandResult.Success();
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

        var res = context.Game.TryMakeMove(move,out var failReason);
        if (!res)
            return CommandResult.Failure(failReason ?? "");

        return CommandResult.Success();
    }
}

public class StartCommand : Command
{
    public StartCommand() : base("start")
    {
        AddAliases("s");
        AddOverload(0,StartGameTwoPlayer); 
        AddOverload(2,StartGameBot);
    }
    
    private CommandResult StartGameTwoPlayer(CommandContext context)
    {
        if (context.Game.InGame)
            return CommandResult.Failure("There is already a running game");
        
        context.Game.StartDeferred();
        return CommandResult.Success();
    }

    private CommandResult StartGameBot(CommandContext context)
    {
        if (context.Game.InGame)
            return CommandResult.Failure("There is already a running game");

        if (context.Arguments[0].ToLowerInvariant() != "bot")
            return CommandResult.Failure("Argument 1 must be 'bot'");

        var color = context.Arguments[1].ToLowerInvariant();
        if (color != "white" && color != "black")
            return CommandResult.Failure("Argument 2 must be either 'white' or 'black'");
        
        var botColor = color == "white" ? PieceColor.White : PieceColor.Black;
        context.Game.StartBot(botColor);
        return CommandResult.Success();
    }
}

public class FenCommand : Command
{
    public FenCommand() : base("fen")
    {
        AddAliases("usefen");
        AddOverload(6,UseFen);
    }

    private CommandResult UseFen(CommandContext context)
    {
        if (!context.Game.InGame)
            context.Game.StartDeferred();
        
        try
        {
            var board = FEN.Parse(string.Join(' ', context.Arguments));
            context.Game.UseBoard(board);
            return CommandResult.Success();
        }
        catch (FenParseException e)
        {
            return CommandResult.Failure($"{e.GetType().FullName}: {e.Message}");
        }
    }
}

public static class CommandRegistry
{
    public static List<Command> CommandList { get; } =
    [
        new QuitCommand(),
        new MoveCommand(),
        new StartCommand(),
        new FenCommand()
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