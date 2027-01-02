using System.Globalization;

namespace Profiler.Tests;

internal sealed record RecordedTree(string[] Columns, int Mismatches, IReadOnlyList<RecordedPath> Paths)
{
    public static RecordedTree Read(string file)
    {
        string[] lines = File.ReadAllLines(file);
        Dictionary<string, string> names = lines.Where(line => line.StartsWith('N')).Select(line => line.Split('\t')).ToDictionary(cells => cells[1], cells => cells[3]);
        RecordedPath[] paths = lines.Where(line => line.StartsWith('T')).Select(line => RecordedPath.Read(line.Split('\t'), names)).ToArray();
        return new RecordedTree(lines[0].Split('\t')[1..], int.Parse(lines[1].Split(' ')[1], CultureInfo.InvariantCulture), paths);
    }

    public long Calls(string method)
    {
        return (long)Sum(method, "calls");
    }

    public double Sum(string method, string column)
    {
        int index = Array.IndexOf(Columns, column);
        return Paths.Where(path => path.Method == $"KnownWork.{method}").Sum(path => double.Parse(path.Values[index], CultureInfo.InvariantCulture));
    }

    public string[] Shape()
    {
        return Paths.Select(path => $"{path.Path} {path.Values[0]}").Order().ToArray();
    }
}
