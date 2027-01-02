using System.Runtime.InteropServices;

namespace ABox.Profiler.Methods;

internal unsafe struct MethodHandle
{
    public nint Function;
    public int Id;

    public static MethodHandle* Create(nint function, int id)
    {
        MethodHandle* handle = (MethodHandle*)NativeMemory.Alloc((nuint)sizeof(MethodHandle));
        handle->Function = function;
        handle->Id = id;
        return handle;
    }
}
