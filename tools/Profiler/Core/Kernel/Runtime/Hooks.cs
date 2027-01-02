using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Methods;
using Silhouette;

namespace ABox.Profiler.Kernel.Runtime;

internal static unsafe class Hooks
{
    private static CallRecorder recorder = null!;
    private static MethodCatalog methods = null!;
    private static HookFlag flag = null!;

    public static void Connect(ICorProfilerInfo3 info, Stubs stubs, CallRecorder recorder, MethodCatalog methods, HookFlag flag)
    {
        Hooks.recorder = recorder;
        Hooks.methods = methods;
        Hooks.flag = flag;
        info.SetEnterLeaveFunctionHooks3(stubs.Enter, stubs.Leave, stubs.Leave).ThrowIfFailed();
        info.SetFunctionIDMapper2(&Map, null).ThrowIfFailed();
    }

    [UnmanagedCallersOnly(EntryPoint = "EnterHook")]
    private static void Enter(MethodHandle* method)
    {
        recorder.Enter(method);
    }

    [UnmanagedCallersOnly(EntryPoint = "LeaveHook")]
    private static void Leave(MethodHandle* method)
    {
        recorder.Leave(method);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint Map(FunctionId function, void* data, int* hasHook)
    {
        nint method = methods.Find(function.Value);
        *hasHook = method != 0 ? 1 : 0;
        if(method == 0)
            return function.Value;
        flag.Close();
        return method;
    }
}
