using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Parts;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.Times;

[Default]
internal sealed class SlowestPaths(CallTimes times): Reporter
{
    private const double SmallestShare = 0.01;

    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"{"total ms",12} {"own ms",12} {"calls",12}  method");
        double minimum = times.Of(tree.Paths).Own * SmallestShare;
        foreach(CallPath path in tree.Paths)
        {
            long total = times.Of(tree.WithCallees(path)).Own;
            CallTime time = times.Of(path);
            if(total >= minimum)
                writer.WriteLine($"{Ticks.ToMilliseconds(total),12:F2} {Ticks.ToMilliseconds(time.Own),12:F2} {time.Calls,12}  {new string(' ', 2 * path.Depth)}{path.Method}");
        }
    }
}
