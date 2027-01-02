using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.SpecialCalls;

internal sealed class Outliers(OutlierCalls outliers): Reporter
{
    private const int Shown = 20;

    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"{"outliers",12}  method, own ms @ start ms of the slowest calls");
        foreach(IGrouping<string, CallPath> method in tree.Methods.Where(paths => outliers.Of(paths).Outliers > 0).OrderByDescending(paths => outliers.Of(paths).Outliers).Take(Shown))
        {
            CallComparison comparison = outliers.Of(method);
            writer.WriteLine($"{comparison.Outliers,12}  {method.Key}");
            foreach(SpecialCall call in comparison.Slowest)
            {
                if(call.Own > 0)
                    writer.WriteLine($"{"",16}{Ticks.ToMilliseconds(call.Own):F3} @ {Ticks.ToMilliseconds(call.Start):F3}");
            }
        }
    }
}
