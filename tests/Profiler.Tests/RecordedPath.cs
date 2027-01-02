using System.Globalization;

namespace Profiler.Tests;

internal sealed record RecordedPath(long Calls, double OwnTime, double TotalTime, string Path)
{
    public static RecordedPath Read(string line)
    {
        string[] cells = line.Split('\t');
        return new RecordedPath(
            long.Parse(cells[0], CultureInfo.InvariantCulture),
            double.Parse(cells[1], CultureInfo.InvariantCulture),
            double.Parse(cells[2], CultureInfo.InvariantCulture),
            cells[3]);
    }
}
