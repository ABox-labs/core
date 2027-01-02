using ABox.Profiler.Methods;

namespace ABox.Profiler.Calls;

internal unsafe struct CallFrame
{
    public CallNode* Node;
    public MethodHandle* Method;
    public long Start;
    public long Children;

    public static long* Numbers(CallFrame* frame)
    {
        return (long*)(frame + 1);
    }
}
