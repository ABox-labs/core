namespace ABox.Profiler.Runner.Reports;

internal sealed class Report(CallTree tree)
{
    private const int SlowestMethods = 20;
    private const double SmallestShare = 0.01;

    public void Write(TextWriter writer)
    {
        writer.WriteLine();
        writer.WriteLine(tree.File);
        WriteMethods(writer);
        WritePaths(writer);
    }

    private void WriteMethods(TextWriter writer)
    {
        writer.WriteLine();
        writer.WriteLine("Slowest methods by own time");
        writer.WriteLine($"{"own ms",12} {"calls",12}  method");
        IEnumerable<IGrouping<string, CallPath>> slowest = tree.Paths
            .GroupBy(path => path.Method)
            .OrderByDescending(paths => paths.Sum(path => path.OwnTime))
            .Take(SlowestMethods);
        foreach(IGrouping<string, CallPath> paths in slowest)
            writer.WriteLine(FormattableString.Invariant($"{paths.Sum(path => path.OwnTime),12:F2} {paths.Sum(path => path.Calls),12}  {paths.Key}"));
    }

    private void WritePaths(TextWriter writer)
    {
        writer.WriteLine();
        writer.WriteLine("Call tree: paths with 1% or more of the time");
        writer.WriteLine($"{"total ms",12} {"own ms",12} {"calls",12}  method");
        double minimum = tree.Paths.Sum(path => path.OwnTime) * SmallestShare;
        foreach(CallPath path in tree.Paths.Where(path => path.TotalTime >= minimum))
            writer.WriteLine(FormattableString.Invariant($"{path.TotalTime,12:F2} {path.OwnTime,12:F2} {path.Calls,12}  {new string(' ', 2 * path.Depth)}{path.Method}"));
    }
}
