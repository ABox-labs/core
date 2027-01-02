using ABox.Profiler.Kernel.Methods;

namespace ABox.Profiler.Kernel.Calls;

internal unsafe struct CallFrame
{
    public FrameKind Kind;
    public int AsyncCall;
    public CallNode* Node;
    public MethodHandle* Method;
    public long Start;
    public long Children;
    public long OtherPaths;
}
