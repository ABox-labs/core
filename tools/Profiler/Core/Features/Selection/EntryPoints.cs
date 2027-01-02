using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Listeners;
using ABox.Profiler.Kernel.Parts;

namespace ABox.Profiler.Features.Selection;

[Default]
internal sealed class EntryPoints: Listener<MethodCompiled>
{
    public override bool Accepts(in MethodCompiled found)
    {
        return found.IsEntryPoint && !found.IsSmallMember;
    }
}
