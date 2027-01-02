namespace ABox.Profiler.Metrics;

internal sealed unsafe class Allocations(): Metric(2)
{
    public override string[] Columns => ["objects", "bytes"];

    public override void Allocated(long* node, long bytes)
    {
        node[0]++;
        node[1] += bytes;
    }

    public override string Write(long* node)
    {
        return $"{node[0]}\t{node[1]}";
    }
}
