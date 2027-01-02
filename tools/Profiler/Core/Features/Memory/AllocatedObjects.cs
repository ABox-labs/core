using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Features.Memory;

internal sealed class AllocatedObjects: Metric<ObjectAllocated, AllocatedMemory>
{
    protected override void Record(in ObjectAllocated found, ref AllocatedMemory value)
    {
        value.Objects++;
        value.Bytes += found.Bytes;
    }

    protected override void Merge(ref AllocatedMemory into, in AllocatedMemory from)
    {
        into.Objects += from.Objects;
        into.Bytes += from.Bytes;
    }
}
