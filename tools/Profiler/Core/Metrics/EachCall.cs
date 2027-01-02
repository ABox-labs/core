using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal sealed unsafe class EachCall(string path): Metric(0)
{
    [ThreadStatic]
    private static CallBuffer? current;

    private readonly FileStream stream = new(path, FileMode.Create);
    private readonly List<CallBuffer> buffers = new();

    public override string[] Columns => [];

    public override void Leave(in Call call, long* node, long* frame)
    {
        CallBuffer buffer = current ?? NewBuffer();
        buffer.Add(call);
        if(buffer.IsFull)
            Flush(buffer);
    }

    public override string Write(long* node)
    {
        return "";
    }

    public override void Close()
    {
        lock(buffers)
            buffers.ForEach(Flush);
        stream.Dispose();
    }

    private CallBuffer NewBuffer()
    {
        CallBuffer buffer = new();
        lock(buffers)
            buffers.Add(buffer);
        return current = buffer;
    }

    private void Flush(CallBuffer buffer)
    {
        lock(stream)
            buffer.MoveTo(stream);
    }
}
