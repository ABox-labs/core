namespace ABox.Profiler.Runner.Reports;

internal sealed record CallPath(string Path, string Method, int Depth, long Calls, double OwnTime, double TotalTime);
