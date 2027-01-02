using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Parts;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.Times;

[Default]
internal sealed class SlowestMethods(CallTimes times): Reporter
{
    private const int Shown = 20;

    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"{"own ms",12} {"calls",12} {"longest ms",12}  method");
        foreach(IGrouping<string, CallPath> method in tree.Methods.OrderByDescending(paths => times.Of(paths).Own).Take(Shown))
        {
            CallTime time = times.Of(method);
            writer.WriteLine($"{Ticks.ToMilliseconds(time.Own),12:F2} {time.Calls,12} {Ticks.ToMilliseconds(time.Longest),12:F2}  {method.Key}");
        }
    }
}
