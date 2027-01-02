using System.Text;
using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal sealed unsafe class Outliers(): Metric(SlowestCalls + (2 * Kept))
{
    private const int Calls = 0;
    private const int OwnTime = 1;
    private const int Found = 2;
    private const int SlowestCalls = 3;
    private const int Kept = 5;
    private const int CallsBeforeFirst = 30;
    private const int TimesSlowerThanAverage = 10;

    private readonly long minimum = Ticks.FromMicroseconds(50);

    public override string[] Columns => ["outliers", "slowest_ms@start_ms"];

    public override void Leave(in Call call, long* node, long* frame)
    {
        if(IsOutlier(call.Own, node))
        {
            node[Found]++;
            Keep(node, call.Own, call.Start);
        }

        node[Calls]++;
        node[OwnTime] += call.Own;
    }

    public override void Merge(long* into, long* from)
    {
        for(int i = 0; i < SlowestCalls; i++)
            into[i] += from[i];
        for(int i = SlowestCalls; i < NodeNumbers; i += 2)
            Keep(into, from[i], from[i + 1]);
    }

    public override string Write(long* node)
    {
        StringBuilder text = new($"{node[Found]}\t");
        for(int i = SlowestCalls; i < NodeNumbers; i += 2)
        {
            if(node[i] != 0)
                text.Append(FormattableString.Invariant($"{Ticks.ToMilliseconds(node[i]):F3}@{Ticks.ToMilliseconds(node[i + 1]):F3} "));
        }

        return text.ToString().TrimEnd(' ');
    }

    private bool IsOutlier(long own, long* node)
    {
        return own > minimum
            && node[Calls] >= CallsBeforeFirst
            && own * node[Calls] > TimesSlowerThanAverage * node[OwnTime];
    }

    private void Keep(long* node, long own, long start)
    {
        int shortest = SlowestCalls;
        for(int i = SlowestCalls + 2; i < NodeNumbers; i += 2)
        {
            if(node[i] < node[shortest])
                shortest = i;
        }

        if(own <= node[shortest])
            return;
        node[shortest] = own;
        node[shortest + 1] = start;
    }
}
