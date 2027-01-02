using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ABox.Profiler.Calls;

internal unsafe struct CallThread
{
    private const int FirstCapacity = 1024;
    private const int MaximumUnwinds = 64;

    public CallNode* Root;
    public int Depth;
    public int Run;
    public int Number;
    public CallThread* Next;
    private byte* stack;
    private int capacity;
    private int unwinds;
    private fixed long unwinding[MaximumUnwinds];

    public static CallThread* Create(int number, int nodeSize, int frameSize)
    {
        CallThread* thread = (CallThread*)NativeMemory.AllocZeroed((nuint)sizeof(CallThread));
        thread->Root = CallNode.Create(CallNode.Root, nodeSize);
        thread->Number = number;
        thread->capacity = FirstCapacity;
        thread->stack = (byte*)NativeMemory.AllocZeroed(FirstCapacity, (nuint)frameSize);
        return thread;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly CallFrame* Frame(int index, int frameSize)
    {
        return (CallFrame*)(stack + ((nint)index * frameSize));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CallFrame* Push(int frameSize)
    {
        if(Depth == capacity)
            Grow(frameSize);
        return Frame(Depth++, frameSize);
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

    private void Grow(int frameSize)
    {
        capacity *= 2;
        stack = (byte*)NativeMemory.Realloc(stack, (nuint)capacity * (nuint)frameSize);
    }
}
