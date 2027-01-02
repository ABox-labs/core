using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal sealed unsafe class CallsAndTime(): Metric(3)
{
    public override string[] Columns => ["calls", "own_ms", "total_ms"];

    public override void Enter(long* node, long* frame)
    {
        node[0]++;
    }

    public override void Leave(in Call call, long* node, long* frame)
    {
        node[1] += call.Own;
        node[2] += call.Total;
    }

    public override string Write(long* node)
    {
        return FormattableString.Invariant($"{node[0]}\t{Ticks.ToMilliseconds(node[1]):F4}\t{Ticks.ToMilliseconds(node[2]):F4}");
    }
}
