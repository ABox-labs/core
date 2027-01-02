using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ABox.Profiler.Kernel.Calls;

internal unsafe struct CallThread
{
    private const int FirstCapacity = 1024;
    private const int MaximumUnwinds = 64;

    public CallNode* Root;
    public int Depth;
    public int Run;
    public int Number;
    public CallThread* Next;
    private CallFrame* stack;
    private int capacity;
    private int unwinds;
    private fixed long unwinding[MaximumUnwinds];

    public readonly CallFrame* Top => Depth > 0 ? stack + Depth - 1 : null;

    public readonly CallNode* Node => Depth > 0 ? Top->Node : Root;

    public static CallThread* Create(int number, int valuesSize)
    {
        CallThread* thread = (CallThread*)NativeMemory.AllocZeroed((nuint)sizeof(CallThread));
        thread->Root = CallNode.Create(CallNode.Root, null, valuesSize);
        thread->Number = number;
        thread->capacity = FirstCapacity;
        thread->stack = (CallFrame*)NativeMemory.AllocZeroed(FirstCapacity, (nuint)sizeof(CallFrame));
        return thread;
    }

    public readonly CallFrame* Frame(int index)
    {
        return stack + index;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CallFrame* Push(FrameKind kind, CallNode* node)
    {
        if(Depth == capacity)
            Grow();
        CallFrame* frame = stack + Depth;
        Depth++;
        *frame = default;
        frame->Kind = kind;
        frame->Node = node;
        return frame;
    }

    public void Restart(int run)
    {
        Run = run;
        Depth = 0;
        unwinds = 0;
    }

    public void StartUnwind(nint function)
    {
        if(unwinds < MaximumUnwinds)
            unwinding[unwinds] = function;
        unwinds++;
    }

    public nint EndUnwind()
    {
        if(unwinds == 0)
            return 0;
        unwinds--;
        return unwinds < MaximumUnwinds ? (nint)unwinding[unwinds] : 0;
    }

    private void Grow()
    {
        capacity *= 2;
        stack = (CallFrame*)NativeMemory.Realloc(stack, (nuint)capacity * (nuint)sizeof(CallFrame));
    }
}
