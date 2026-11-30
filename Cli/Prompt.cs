using System.Drawing;
using Pastel;
using ChessEngine.Core.Utils;
using System.Text.RegularExpressions;

namespace ChessEngine.Cli;

public class Prompt
{
    private readonly string _prompt;
    
    public Prompt(string prompt)
    {
        _prompt = prompt;
    }
    
    public string GetInput()
    {
        string buffer = "";

        int startRow = Console.CursorTop;
        int startColumn = Console.CursorLeft;
        
        while (true)
        {
            Redraw(startRow,startColumn,buffer);

            var ki = Console.ReadKey(true);

            switch (ki.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine(); return buffer;
                case ConsoleKey.Backspace:
                    if (buffer.Length > 0)
                        buffer = buffer[..^1];
                    break;
                default:
                    if (!char.IsControl(ki.KeyChar))
                        buffer += ki.KeyChar;
                    break;
            }
        }
    }
    
    private void Redraw(int row, int column, string buffer)
    {
        Console.SetCursorPosition(column, row);

        Console.Write("\x1b[2K");

        Console.Write(_prompt);
        WriteHighlighted(buffer);

        int cursorColumn = Console.CursorLeft;

        if (cursorColumn >= Console.WindowWidth)
            cursorColumn = Console.WindowWidth-1;
        
        Console.SetCursorPosition(cursorColumn,row);
    }

    private static void WriteHighlighted(string input)
    {
        foreach (var part in Highlight(input))
        {
            Console.Write(part.Text.Pastel(part.Color));
        }
    }
    
    private static IEnumerable<(string Text, Color Color)> Highlight(string input)
    {
        var parts = Regex.Split(input, @"(\s+)");
        // bool firstWord = true;

        foreach (var part in parts)
        {
            if (part.Length == 0) continue;

            if (GetArgType(part) == ArgType.Number)
                yield return (part, Color.LightBlue);
            else
                yield return (part, Color.White);
        }
    }
    
    private static ArgType GetArgType(string arg)
    {
        arg = arg.Trim();
        if (int.TryParse(arg, out var _))
            return ArgType.Number;
        return ArgType.None;
    }
        
    private enum ArgType
    {
        None,
        Number,
    }
}