using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Listeners;

namespace ABox.Profiler.Features.Selection;

internal sealed class AllMethods: Listener<MethodCompiled>
{
    public override bool Accepts(in MethodCompiled found)
    {
        return true;
    }
}
