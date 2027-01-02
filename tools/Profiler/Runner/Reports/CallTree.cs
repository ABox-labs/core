using System.Globalization;

namespace ABox.Profiler.Runner.Reports;

internal sealed record CallTree(string File, IReadOnlyList<CallPath> Paths)
{
    public static CallTree Read(string file)
    {
        Dictionary<string, string> names = new();
        List<CallPath> paths = new();
        foreach(string line in System.IO.File.ReadLines(file))
        {
            string[] cells = line.Split('\t');
            if(cells[0] == "N")
                names.Add(cells[1], cells[3]);
            else if(cells[0] == "T")
                paths.Add(ReadPath(cells, names));
        }

        return new CallTree(file, paths);
    }

    private static CallPath ReadPath(string[] cells, Dictionary<string, string> names)
    {
        string[] ids = cells[1].Split('/', StringSplitOptions.RemoveEmptyEntries);
        return new CallPath(
            cells[1],
            names[ids[^1]],
            ids.Length - 1,
            long.Parse(cells[2], CultureInfo.InvariantCulture),
            double.Parse(cells[3], CultureInfo.InvariantCulture),
            double.Parse(cells[4], CultureInfo.InvariantCulture));
    }
}
