namespace ABox.Profiler.Kernel.Calls;

internal sealed unsafe class WaitingCall(CallNode* node, long start)
{
    public CallNode* Node { get; } = node;

    public long Start { get; set; } = start;
}
