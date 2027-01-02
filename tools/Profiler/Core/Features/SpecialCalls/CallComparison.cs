namespace ABox.Profiler.Features.SpecialCalls;

internal struct CallComparison
{
    public long Calls;
    public long Own;
    public long Outliers;
    public SlowestCalls Slowest;
}
