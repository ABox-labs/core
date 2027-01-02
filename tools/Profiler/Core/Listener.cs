using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ABox.Profiler.Calls;
using ABox.Profiler.Control;
using ABox.Profiler.Hooks;
using ABox.Profiler.Methods;
using ABox.Profiler.Metrics;
using Silhouette;

namespace ABox.Profiler;

[Profiler("3D2F1A54-7B0C-4E0B-9C55-0C4B4E6F2A11")]
internal sealed unsafe partial class Listener: CorProfilerCallback5Base
{
    private const int FirstVersionWithInliners = 10;

    private const COR_PRF_MONITOR Events = COR_PRF_MONITOR.COR_PRF_MONITOR_JIT_COMPILATION
        | COR_PRF_MONITOR.COR_PRF_MONITOR_EXCEPTIONS
        | COR_PRF_MONITOR.COR_PRF_ENABLE_REJIT;

    private const COR_PRF_MONITOR AllocationEvents = COR_PRF_MONITOR.COR_PRF_ENABLE_OBJECT_ALLOCATED
        | COR_PRF_MONITOR.COR_PRF_MONITOR_OBJECT_ALLOCATED;

    private static Listener instance = null!;

    private Settings settings = null!;
    private Metric[] metrics = null!;
    private MethodCatalog methods = null!;
    private HookFlag hookFlag = null!;
    private Measurement measurement = null!;

    protected override HResult Initialize(int version)
    {
        if(version < FirstVersionWithInliners)
            return HResult.CORPROF_E_PROFILER_CANCEL_ACTIVATION;
        instance = this;
        settings = Settings.Read();
        Log log = new($"{settings.Output}.log");
        try
        {
            Prepare(log);
        }
        catch(Exception exception)
        {
            log.Write(exception.Message);
            return HResult.CORPROF_E_PROFILER_CANCEL_ACTIVATION;
        }

        return HResult.S_OK;
    }

    private void Prepare(Log log)
    {
        metrics = MetricList.Create(settings);
        CallTree.Prepare(metrics);
        MethodNames names = new();
        methods = new MethodCatalog(ICorProfilerInfo3, settings.Assemblies, new MethodRule(settings.Methods, settings.Details), names);
        Stubs stubs = new();
        ListenToMethods(stubs);
        Recompiler recompiler = new(ICorProfilerInfo10, methods, log);
        measurement = new Measurement(stubs, methods, recompiler, new CallTreeFile(metrics, names));
        if(settings.IsOnAtStart)
            measurement.Start();
        if(settings.Control.Length > 0)
            new ControlFile(settings.Control, settings.Output, measurement, log).Watch();
    }

    private void ListenToMethods(Stubs stubs)
    {
        COR_PRF_MONITOR events = metrics.OfType<Allocations>().Any() ? Events | AllocationEvents : Events;
        hookFlag = new HookFlag(ICorProfilerInfo3, events);
        ICorProfilerInfo3.SetEventMask(events).ThrowIfFailed();
        ICorProfilerInfo3.SetEnterLeaveFunctionHooks3(stubs.Enter, stubs.Leave, stubs.Leave).ThrowIfFailed();
        ICorProfilerInfo3.SetFunctionIDMapper2(&Map, null).ThrowIfFailed();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint Map(FunctionId function, void* data, int* hasHook)
    {
        nint method = instance.methods.Find(function.Value);
        *hasHook = method != 0 ? 1 : 0;
        if(method == 0)
            return function.Value;
        instance.hookFlag.Close();
        return method;
    }

    protected override HResult JITCompilationStarted(FunctionId function, bool isSafeToBlock)
    {
        if(CallTree.IsOn && methods.Find(function.Value) != 0)
            hookFlag.Open();
        return HResult.S_OK;
    }

    protected override HResult JITCompilationFinished(FunctionId function, HResult status, bool isSafeToBlock)
    {
        if(methods.Find(function.Value) != 0)
            hookFlag.CloseAll();
        return HResult.S_OK;
    }

    protected override HResult GetReJITParameters(ModuleId module, MdMethodDef method, ICorProfilerFunctionControl control)
    {
        return HResult.S_OK;
    }

    protected override HResult ReJITCompilationStarted(FunctionId function, ReJITId id, bool isSafeToBlock)
    {
        return JITCompilationStarted(function, isSafeToBlock);
    }

    protected override HResult ReJITCompilationFinished(FunctionId function, ReJITId id, HResult status, bool isSafeToBlock)
    {
        return JITCompilationFinished(function, status, isSafeToBlock);
    }

    protected override HResult JITInlining(FunctionId caller, FunctionId callee, out bool canInline)
    {
        canInline = !CallTree.IsOn || methods.Find(callee.Value) == 0;
        return HResult.S_OK;
    }

    protected override HResult ExceptionUnwindFunctionEnter(FunctionId function)
    {
        CallTree.StartUnwind(function.Value);
        return HResult.S_OK;
    }

    protected override HResult ExceptionUnwindFunctionLeave()
    {
        CallTree.EndUnwind(isCaught: false);
        return HResult.S_OK;
    }

    protected override HResult ExceptionCatcherEnter(FunctionId function, ObjectId exception)
    {
        CallTree.EndUnwind(isCaught: true);
        return HResult.S_OK;
    }

    protected override HResult ObjectAllocated(ObjectId instance, ClassId type)
    {
        HResult<nint> size = ICorProfilerInfo4.GetObjectSize2(instance);
        if(size.Error.IsOK)
            CallTree.Allocated(size.Result);
        return HResult.S_OK;
    }

    protected override HResult Shutdown()
    {
        measurement.Stop($"{settings.Output}.tsv");
        foreach(Metric metric in metrics)
            metric.Close();
        return HResult.S_OK;
    }
}
