using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Methods;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Features.SpecialCalls;

internal sealed unsafe class RecordedCalls(Settings settings, MethodNames names): Metric<CallEnded>
{
    private readonly StreamWriter writer = new($"{settings.Output}.calls.tsv");

    public override int Size => 0;

    public override void Record(in CallEnded found, byte* values)
    {
        lock(writer)
            writer.WriteLine($"{Ticks.ToMilliseconds(found.Start):F4}\t{Ticks.ToMilliseconds(found.Total):F4}\t{Ticks.ToMilliseconds(found.Own):F4}\t{found.Thread}\t{names.Of(found.Method)}");
    }

    public override void Merge(byte* into, byte* from) { }

    public string Save()
    {
        lock(writer)
            writer.Flush();
        return $"{settings.Output}.calls.tsv";
    }
}
