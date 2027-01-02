using System.Runtime.InteropServices;
using ABox.Profiler.Calls;

namespace ABox.Profiler.Metrics;

internal sealed unsafe class CallBuffer
{
    private const int Size = 16384;

    private readonly Call* calls = (Call*)NativeMemory.Alloc(Size, (nuint)sizeof(Call));
    private int count;

    public bool IsFull => count == Size;

    public void Add(in Call call)
    {
        calls[count] = call;
        count++;
    }

    public void MoveTo(Stream stream)
    {
        stream.Write(new ReadOnlySpan<byte>(calls, count * sizeof(Call)));
        count = 0;
    }
}
