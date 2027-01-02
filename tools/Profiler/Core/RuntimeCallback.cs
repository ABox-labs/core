using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Control;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Listeners;
using ABox.Profiler.Kernel.Methods;
using ABox.Profiler.Kernel.Metrics;
using ABox.Profiler.Kernel.Parts;
using ABox.Profiler.Kernel.Reporters;
using ABox.Profiler.Kernel.Runtime;
using Silhouette;

namespace ABox.Profiler;

[Profiler("3D2F1A54-7B0C-4E0B-9C55-0C4B4E6F2A11")]
internal sealed unsafe partial class RuntimeCallback: CorProfilerCallback10Base
{
    private const int FirstVersionWithTaskEvents = 12;

    private const COR_PRF_MONITOR Events = COR_PRF_MONITOR.COR_PRF_MONITOR_JIT_COMPILATION
        | COR_PRF_MONITOR.COR_PRF_MONITOR_EXCEPTIONS
        | COR_PRF_MONITOR.COR_PRF_ENABLE_REJIT;

    private const COR_PRF_MONITOR AllocationEvents = COR_PRF_MONITOR.COR_PRF_ENABLE_OBJECT_ALLOCATED
        | COR_PRF_MONITOR.COR_PRF_MONITOR_OBJECT_ALLOCATED;

    private Settings settings = null!;
    private CallRecorder recorder = null!;
    private MethodCatalog methods = null!;
    private HookFlag hookFlag = null!;
    private TaskEvents taskEvents = null!;
    private Measurement measurement = null!;

    protected override HResult Initialize(int version)
    {
        if(version < FirstVersionWithTaskEvents)
            return HResult.CORPROF_E_PROFILER_CANCEL_ACTIVATION;
        settings = Settings.Read();
        Log log = new($"{settings.Output}.log");
        try
        {
            Prepare(log);
        }
        catch(Exception exception)
        {
            log.Write((exception.InnerException ?? exception).Message);
            return HResult.CORPROF_E_PROFILER_CANCEL_ACTIVATION;
        }

        return HResult.S_OK;
    }

    private void Prepare(Log log)
    {
        MethodNames names = new();
        PartCatalog parts = new(settings, names);
        Listener[] listeners = parts.Create<Listener>(settings.Listeners);
        Reporter[] reporters = parts.Create<Reporter>(settings.Reporters);
        recorder = new CallRecorder(listeners, parts.Used<Metric>(), names);
        methods = new MethodCatalog(ICorProfilerInfo3, settings.Assemblies, new Feed<MethodCompiled>(listeners, []), names);
        Stubs stubs = new();
        ListenToRuntime(stubs);
        measurement = new Measurement(settings, recorder, stubs, methods, new Recompiler(ICorProfilerInfo10, methods, log), new Report(reporters, recorder));
        if(settings.IsOnAtStart)
            measurement.Start();
        if(settings.Control.Length > 0)
            new ControlFile(settings.Control, settings.Output, measurement, log).Watch();
    }

    private void ListenToRuntime(Stubs stubs)
    {
        COR_PRF_MONITOR events = recorder.UsesAllocations ? Events | AllocationEvents : Events;
        hookFlag = new HookFlag(ICorProfilerInfo5, events);
        hookFlag.Set(events).ThrowIfFailed();
        Hooks.Connect(ICorProfilerInfo3, stubs, recorder, methods, hookFlag);
        taskEvents = new TaskEvents(new AsyncCalls(recorder));
        TaskEvents.Listen(ICorProfilerInfo12);
    }

    protected override HResult EventPipeEventDelivered(nint provider, int id, int version, uint metadataSize, byte* metadata, uint size, byte* data, in Guid activity, in Guid related, ThreadId thread, uint frames, nint* stack)
    {
        taskEvents.Receive(id, new ReadOnlySpan<byte>(data, (int)size));
        return HResult.S_OK;
    }

    protected override HResult JITCompilationStarted(FunctionId function, bool isSafeToBlock)
    {
        if(recorder.IsOn && methods.Find(function.Value) != 0)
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
        canInline = !recorder.IsOn || methods.Find(callee.Value) == 0;
        return HResult.S_OK;
    }

    protected override HResult ExceptionUnwindFunctionEnter(FunctionId function)
    {
        recorder.StartUnwind(function.Value);
        return HResult.S_OK;
    }

    protected override HResult ExceptionUnwindFunctionLeave()
    {
        recorder.EndUnwind(isCaught: false);
        return HResult.S_OK;
    }

    protected override HResult ExceptionCatcherEnter(FunctionId function, ObjectId exception)
    {
        recorder.EndUnwind(isCaught: true);
        return HResult.S_OK;
    }

    protected override HResult ObjectAllocated(ObjectId instance, ClassId type)
    {
        HResult<nint> size = ICorProfilerInfo4.GetObjectSize2(instance);
        if(size.Error.IsOK)
            recorder.Allocate(size.Result);
        return HResult.S_OK;
    }

    protected override HResult Shutdown()
    {
        measurement.Stop($"{settings.Output}.txt");
        return HResult.S_OK;
    }
}
