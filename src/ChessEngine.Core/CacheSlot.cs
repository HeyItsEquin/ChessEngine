namespace ChessEngine.Core;

internal sealed class CacheSlot<T> where T : class
{
    private readonly Func<long> _versionOf;
    private readonly Func<T> _build;

    private long _stamp = long.MinValue;
    private T? _value;

    internal CacheSlot(Func<long> versionOf, Func<T> build)
    {
        _versionOf = versionOf;
        _build = build;
    }

    internal bool IsValid => _value is not null && _stamp == _versionOf();
    
    internal T Value => _value!;
    
    internal T Get()
    {
        if (IsValid) return _value!;

        var stamp = _versionOf();
        var built = _build();

        _value = built;
        _stamp = stamp;
        return built;
    }

    internal void Invalidate()
    {
        _value = null;
        _stamp = long.MinValue;
    }
}