using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.Times;

internal sealed class AllPaths(CallTimes times): Reporter
{
    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine("calls\town_ms\ttotal_ms\tpath");
        foreach(CallPath path in tree.Paths)
        {
            CallTime time = times.Of(path);
            long total = times.Of(tree.WithCallees(path)).Own;
            writer.WriteLine($"{time.Calls}\t{Ticks.ToMilliseconds(time.Own):F4}\t{Ticks.ToMilliseconds(total):F4}\t{path}");
        }
    }
}
