namespace OpenMeters;

public sealed class MeterLog
{
    public List<string> Lines { get; } = [];
}

public sealed class Tally<T>(MeterLog log) where T : struct
{
    public void Add(int count)
    {
        log.Lines.Add($"Tally {typeof(T).Name} {count}");
    }
}
