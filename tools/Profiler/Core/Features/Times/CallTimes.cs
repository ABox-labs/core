using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Features.Times;

internal sealed class CallTimes: Metric<CallEnded, CallTime>
{
    protected override void Record(in CallEnded found, ref CallTime value)
    {
        value.Calls += found.IsContinuation ? 0 : 1;
        value.Own += found.Own;
        value.Longest = Math.Max(value.Longest, found.Total);
    }

    protected override void Merge(ref CallTime into, in CallTime from)
    {
        into.Calls += from.Calls;
        into.Own += from.Own;
        into.Longest = Math.Max(into.Longest, from.Longest);
    }
}
