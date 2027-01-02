namespace ABox.Profiler.Calls;

internal struct Call
{
    public int Method;
    public int Depth;
    public int Thread;
    public long Start;
    public long Total;
    public long Own;
}
