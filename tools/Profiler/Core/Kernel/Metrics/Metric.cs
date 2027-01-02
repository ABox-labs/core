using ABox.Profiler.Kernel.Calls;

namespace ABox.Profiler.Kernel.Metrics;

internal abstract unsafe class Metric
{
    public abstract int Size { get; }

    public int Offset { get; set; }

    public abstract void Merge(byte* into, byte* from);
}

internal abstract unsafe class Metric<TEvent>: Metric
{
    public abstract void Record(in TEvent found, byte* values);
}

internal abstract unsafe class Metric<TEvent, TValue>: Metric<TEvent>
    where TValue : unmanaged
{
    public sealed override int Size => sizeof(TValue);

    public sealed override void Record(in TEvent found, byte* values)
    {
        Record(found, ref Value(values));
    }

    public sealed override void Merge(byte* into, byte* from)
    {
        Merge(ref Value(into), Value(from));
    }

    public TValue Of(params IEnumerable<CallPath> paths)
    {
        TValue sum = default;
        foreach(CallPath path in paths)
            Merge(ref sum, Value(path.Values));
        return sum;
    }

    protected abstract void Record(in TEvent found, ref TValue value);

    protected abstract void Merge(ref TValue into, in TValue from);

    private ref TValue Value(byte* values)
    {
        return ref *(TValue*)(values + Offset);
    }
}
