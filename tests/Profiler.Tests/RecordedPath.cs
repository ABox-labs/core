namespace Profiler.Tests;

internal sealed record RecordedPath(string Path, string Method, string[] Values)
{
    public static RecordedPath Read(string[] cells, Dictionary<string, string> names)
    {
        string[] path = cells[1].Split('/', StringSplitOptions.RemoveEmptyEntries).Select(id => names[id]).ToArray();
        return new RecordedPath(string.Join(" > ", path), path[^1], cells[2..]);
    }
}
