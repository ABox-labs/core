using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Parts;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.Async;

[Default]
internal sealed class Waits(WaitTimes times): Reporter
{
    private const int Shown = 20;

    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"{"waited ms",12} {"waits",12}  method");
        foreach(IGrouping<string, CallPath> method in tree.Methods.Where(paths => times.Of(paths).Waits > 0).OrderByDescending(paths => times.Of(paths).Waited).Take(Shown))
        {
            WaitTime time = times.Of(method);
            writer.WriteLine($"{Ticks.ToMilliseconds(time.Waited),12:F2} {time.Waits,12}  {method.Key}");
        }
    }
}
