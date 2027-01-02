using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Features.SpecialCalls;

internal sealed class OutlierCalls: Metric<CallEnded, CallComparison>
{
    private const int CallsBeforeFirst = 30;
    private const int TimesSlowerThanAverage = 10;

    private readonly long minimum = Ticks.FromMicroseconds(50);

    protected override void Record(in CallEnded found, ref CallComparison value)
    {
        if(IsOutlier(found.Own, value))
        {
            value.Outliers++;
            value.Slowest.Keep(new SpecialCall { Own = found.Own, Start = found.Start });
        }

        value.Calls++;
        value.Own += found.Own;
    }

    protected override void Merge(ref CallComparison into, in CallComparison from)
    {
        into.Calls += from.Calls;
        into.Own += from.Own;
        into.Outliers += from.Outliers;
        foreach(SpecialCall call in from.Slowest)
            into.Slowest.Keep(call);
    }

    private bool IsOutlier(long own, in CallComparison value)
    {
        return own > minimum
            && value.Calls >= CallsBeforeFirst
            && own * value.Calls > TimesSlowerThanAverage * value.Own;
    }
}
