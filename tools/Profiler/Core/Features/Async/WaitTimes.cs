using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Features.Async;

internal sealed class WaitTimes: Metric<CallContinued, WaitTime>
{
    protected override void Record(in CallContinued found, ref WaitTime value)
    {
        value.Waits++;
        value.Waited += found.Waited;
    }

    protected override void Merge(ref WaitTime into, in WaitTime from)
    {
        into.Waits += from.Waits;
        into.Waited += from.Waited;
    }
}
