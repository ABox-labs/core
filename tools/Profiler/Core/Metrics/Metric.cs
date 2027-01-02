using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal abstract unsafe class Metric(int nodeNumbers, int frameNumbers = 0)
{
    public int NodeNumbers { get; } = nodeNumbers;

    public int FrameNumbers { get; } = frameNumbers;

    public int Node { get; private set; }

    public int Frame { get; private set; }

    public abstract string[] Columns { get; }

    public void Place(int node, int frame)
    {
        Node = node;
        Frame = frame;
    }

    public virtual void Enter(long* node, long* frame) { }

    public virtual void Leave(in Call call, long* node, long* frame) { }

    public virtual void Allocated(long* node, long bytes) { }

    public virtual void Merge(long* into, long* from)
    {
        for(int i = 0; i < NodeNumbers; i++)
            into[i] += from[i];
    }

    public abstract string Write(long* node);

    public virtual void Close() { }
}
