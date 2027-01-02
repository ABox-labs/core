using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Listeners;

namespace ABox.Profiler.Features.SpecialCalls;

internal sealed class SlowCalls: Listener<CallEnded>
{
    private readonly long minimum = Ticks.FromMicroseconds(1000);

    public override bool Accepts(in CallEnded found)
    {
        return found.Total >= minimum;
    }
}
