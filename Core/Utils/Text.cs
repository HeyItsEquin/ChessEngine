using System.Drawing;
using Pastel;

namespace ChessEngine.Core.Utils;

public enum SemanticColor
{
    Error,
    Warn,
}

public static class Text
{
    public static string Colored(this string text, SemanticColor seman)
    {
        var color = seman switch
        {
            SemanticColor.Error => Color.PaleVioletRed,
            SemanticColor.Warn => Color.LightGoldenrodYellow,
            _ => Color.White
        };
        
        return text.Pastel(color);
    }

    public static string Colored(Color color, string text)
        => text.Pastel(color);
    
    public static string Bold(this string text)
        => $"\x1b[1m{text}\x1b[0m";
}