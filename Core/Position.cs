namespace ChessEngine.Core;

public readonly record struct Position(int x, int y)
{
    public bool IsOnBoard => x >= 1 && x <= 8 && y >= 1 && y <= 8;

    public int ToIndex() => (y-1)*8+(x-1);

    public Position Offset(int dx, int dy) => new(x+dx, y+dy);

    public override string ToString()
    {
        if (!IsOnBoard) return "??";

        string[] cols = ["a","b","c","d","e","f","g","h"];
        return $"{cols[x-1]}{y}";
    }
    
    public static Position FromIndex(int idx)
        => new((idx%8)+1,(idx/8)+1);
}