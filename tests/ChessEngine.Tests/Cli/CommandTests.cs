using System.Reflection;
using ChessEngine.Cli;
using ChessEngine.Cli.Infrastructure;
using ChessEngine.Core;
using Xunit.Sdk;

namespace ChessEngine.Tests.Cli;

/// <summary>
/// Tests for the command layer of the CLI.
/// </summary>
/// <remarks>
/// The CLI project does not expose its internals to the test assembly, so the internal
/// <c>Command.Invoke</c> method is called through reflection. If the CLI ever gains a
/// public entry point, this helper can be replaced by a direct call.
/// </remarks>
public class CommandTests
{
    private static readonly MethodInfo InvokeMethod = typeof(Command).GetMethod(
        "Invoke",
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(string), typeof(List<string>), typeof(Engine)],
        null) ?? throw new InvalidOperationException("Command.Invoke could not be found.");

    private static CommandResult Invoke(Command command, params string[] arguments)
        => (CommandResult)InvokeMethod.Invoke(command, [command.Name, arguments.ToList(), null])!;

    private static CommandResult InvokeWithGame(Command command, Engine? game, params string[] arguments)
        => (CommandResult)InvokeMethod.Invoke(command, [command.Name, arguments.ToList(), game])!;

    [Theory]
    [InlineData("move")]
    [InlineData("m")]
    [InlineData("quit")]
    [InlineData("q")]
    [InlineData("exit")]
    [InlineData("e")]
    [InlineData("x")]
    [InlineData("start")]
    [InlineData("s")]
    [InlineData("fen")]
    [InlineData("usefen")]
    public void KnownVerbs_AreResolved(string verb)
    {
        Assert.True(CommandRegistry.TryGetCommand(verb, out var command));
        Assert.NotNull(command);
        Assert.True(command!.IsInvokedBy(verb));
    }

    [Theory]
    [InlineData("")]
    [InlineData("moves")]
    [InlineData("nonsense")]
    [InlineData("quitnow")]
    public void UnknownVerbs_AreNotResolved(string verb)
    {
        Assert.False(CommandRegistry.TryGetCommand(verb, out var command));
        Assert.Null(command);
    }

    [Fact]
    public void MoveCommand_AppliesTheMove()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "move"), engine, "e2e4");

        Assert.Equal(ResultType.Success, result.Result);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1", engine.Fen);
    }

    [Fact]
    public void MoveCommand_ReportsAnInvalidUciString()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "move"), engine, "nonsense");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Contains("not a valid UCI string", result.Message);
    }

    [Fact]
    public void MoveCommand_ReportsAnIllegalMove()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "move"), engine, "e2e5");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Equal("Illegal Move", result.Message);
    }

    [Fact]
    public void MoveCommand_ReportsAMissingGame()
    {
        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "move"), null, "e2e4");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Equal("You are not currently in a game", result.Message);
    }

    [Fact]
    public void StartCommand_CreatesANewGame()
    {
        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "start"));

        Assert.Equal(ResultType.Success, result.Result);
        Assert.NotNull(result.NewEngine);
        Assert.Equal(GameStatus.Running, result.NewEngine!.Status);
    }

    [Fact]
    public void StartCommand_ReportsAnAlreadyRunningGame()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "start"), engine);

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Equal("There is already a running game", result.Message);
    }

    [Theory]
    [InlineData("bot", "white")]
    [InlineData("bot", "black")]
    public void StartCommand_AcceptsABotGame(string first, string second)
    {
        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "start"), first, second);

        Assert.True(result.Result == ResultType.StartGameBotWhite || result.Result == ResultType.StartGameBotBlack);
        Assert.NotNull(result.NewEngine);
    }

    [Theory]
    [InlineData("bot", "green")]
    [InlineData("player", "white")]
    public void StartCommand_ReportsInvalidBotArguments(string first, string second)
    {
        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "start"), first, second);

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.NotEmpty(result.Message);
    }

    [Fact]
    public void FenCommand_CreatesAGameFromTheGivenFen()
    {
        var fen = "4k3/8/8/8/8/8/8/4K3 w - - 0 1";

        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "fen"),
            fen.Split(' ').ToArray());

        Assert.Equal(ResultType.Success, result.Result);
        Assert.NotNull(result.NewEngine);
        Assert.Equal(fen, result.NewEngine!.Fen);
    }

    [Fact]
    public void FenCommand_ReportsAnInvalidFen()
    {
        // The command expects the six sections of a FEN string.
        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "fen"),
            "8/8/8/8/8/8/8/8", "w", "-", "-", "0", "1");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Contains("FenParseException", result.Message);
    }

    [Fact]
    public void QuitCommand_ExitsTheApplication()
    {
        var result = Invoke(CommandRegistry.CommandList.First(c => c.Name == "quit"));

        Assert.Equal(ResultType.ShouldExit, result.Result);
    }

    [Fact]
    public void QuitCommand_ExitsTheGame()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "quit"), engine, "game");

        Assert.Equal(ResultType.ShouldExitGame, result.Result);
    }

    [Fact]
    public void QuitCommand_ReportsThatThereIsNoRunningGame()
    {
        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "quit"), null, "game");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Equal("There is no running game", result.Message);
    }

    [Fact]
    public void QuitCommand_RejectsAnUnknownArgument()
    {
        var engine = Engine.CreateNewGame();

        var result = InvokeWithGame(CommandRegistry.CommandList.First(c => c.Name == "quit"), engine, "everything");

        Assert.Equal(ResultType.Failure, result.Result);
        Assert.Equal("Argument 1 must be 'game'", result.Message);
    }

    [Fact]
    public void UnknownOverloadCount_ThrowsAnArgumentException()
    {
        // The CLI catches this and reports it to the user.
        var command = CommandRegistry.CommandList.First(c => c.Name == "move");

        var exception = Record.Exception(() => Invoke(command, "e2e4", "e7e5"));

        Assert.NotNull(exception);

        // Reflection wraps the exception, the CLI itself catches the ArgumentException.
        var inner = exception is TargetInvocationException invocation ? invocation.InnerException : exception;
        Assert.IsType<ArgumentException>(inner);
        Assert.Contains("no overload for 2 arguments", inner!.Message);
    }
}
