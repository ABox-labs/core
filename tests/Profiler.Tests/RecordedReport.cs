using System.Globalization;

namespace Profiler.Tests;

internal sealed class RecordedReport(string text)
{
    private readonly string[] sections = text.ReplaceLineEndings("\n").Split("\n== ");

    public string Text => text;

    public bool HasNoMismatches => sections[0].Contains(" 0 mismatches");

    public IReadOnlyList<RecordedPath> Paths => Section("all-paths").Select(RecordedPath.Read).ToArray();

    public string[] Section(string reporter)
    {
        string section = sections.Single(section => section.StartsWith($"{reporter} ==", StringComparison.Ordinal));
        return section.Split('\n', StringSplitOptions.RemoveEmptyEntries)[2..];
    }

    public long Calls(string method)
    {
        return Of(method).Sum(path => path.Calls);
    }

    public double OwnTime(string method)
    {
        return Of(method).Sum(path => path.OwnTime);
    }

    public double TotalTime(string method)
    {
        return Of(method).Sum(path => path.TotalTime);
    }

    public string[] Shape()
    {
        return Paths.Select(path => $"{path.Path} {path.Calls.ToString(CultureInfo.InvariantCulture)}").Order().ToArray();
    }

    private IEnumerable<RecordedPath> Of(string method)
    {
        return Paths.Where(path => path.Path == $"KnownWork.{method}" || path.Path.EndsWith($" > KnownWork.{method}", StringComparison.Ordinal));
    }
}
