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
    
    public static Position? FromUCI(string uci)
    {
        if (uci.Length != 2) return null;
        string[] files = ["a","b","c","d","e","f","g","h"];
        
        var fileStr = uci[0].ToString();
        var rankStr = uci[1].ToString();
        
        var file = files.IndexOf(fileStr);
        if (file < 0) return null; 
        
        if (!int.TryParse(rankStr, out var rank)) return null;
        
        var pos = new Position(file+1,rank);
        if (pos.x > 8 || pos.x < 1 || pos.y > 8 || pos.y < 1) return null;
        
        return pos;
    }
    
    public bool IsLightSquare() => (x+y)%2!=0;
}