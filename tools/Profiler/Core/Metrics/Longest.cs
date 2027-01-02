using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal sealed unsafe class Longest(): Metric(1)
{
    public override string[] Columns => ["longest_ms"];

    public override void Leave(in Call call, long* node, long* frame)
    {
        node[0] = Math.Max(node[0], call.Total);
    }

    public override void Merge(long* into, long* from)
    {
        into[0] = Math.Max(into[0], from[0]);
    }

    public override string Write(long* node)
    {
        return FormattableString.Invariant($"{Ticks.ToMilliseconds(node[0]):F4}");
    }
}
