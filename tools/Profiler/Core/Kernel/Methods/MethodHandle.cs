using System.Runtime.InteropServices;

namespace ABox.Profiler.Kernel.Methods;

internal unsafe struct MethodHandle
{
    public nint Function;
    public int Id;
    public bool IsAsyncBody;

    public static MethodHandle* Create(nint function, int id, bool isAsyncBody)
    {
        MethodHandle* handle = (MethodHandle*)NativeMemory.Alloc((nuint)sizeof(MethodHandle));
        handle->Function = function;
        handle->Id = id;
        handle->IsAsyncBody = isAsyncBody;
        return handle;
    }
}
