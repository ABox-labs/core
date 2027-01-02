using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.SpecialCalls;

internal sealed class EachCall(RecordedCalls calls): Reporter
{
    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"start_ms, total_ms, own_ms, thread and method of each call: {calls.Save()}");
    }
}
