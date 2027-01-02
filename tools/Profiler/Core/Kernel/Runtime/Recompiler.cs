using ABox.Profiler.Kernel.Control;
using ABox.Profiler.Kernel.Methods;
using Silhouette;

namespace ABox.Profiler.Kernel.Runtime;

internal sealed class Recompiler(ICorProfilerInfo10 info, MethodCatalog methods, Log log)
{
    public void AddHooks(MethodKey[] keys)
    {
        if(keys.Length == 0)
            return;
        HResult result = info.RequestReJITWithInliners(COR_PRF_REJIT_FLAGS.COR_PRF_REJIT_BLOCK_INLINING, Modules(keys), Tokens(keys));
        log.Write($"hooks for {keys.Length} methods: {result}");
    }

    public void RemoveHooks(MethodKey[] keys)
    {
        if(keys.Length == 0)
            return;
        HResult result = info.RequestReJIT(Modules(keys), Tokens(keys));
        log.Write($"no hooks for {keys.Length} methods: {result}");
    }

    public void Change(MethodChange change)
    {
        AddHooks(change.Added);
        if(change.Removed.Length == 0)
            return;
        RemoveHooks(change.Removed);
        AddHooks(methods.Measured());
    }

    private static ModuleId[] Modules(MethodKey[] keys)
    {
        return keys.Select(key => new ModuleId(key.Module)).ToArray();
    }

    private static MdMethodDef[] Tokens(MethodKey[] keys)
    {
        return keys.Select(key => new MdMethodDef(new MdToken(key.Token))).ToArray();
    }
}
