using ABox.Profiler.Kernel.Events;
using Silhouette;

namespace ABox.Profiler.Kernel.Methods;

internal sealed unsafe class MethodCatalog(ICorProfilerInfo3 info, string[] assemblies, Feed<MethodCompiled> feed, MethodNames names)
{
    private readonly object access = new();
    private readonly Dictionary<nint, nint> handles = new();
    private readonly Dictionary<MethodKey, KnownMethod> methods = new();
    private readonly Dictionary<nint, string> modules = new();
    private readonly MethodReader reader = new(info);

    public nint Find(nint function)
    {
        lock(access)
        {
            if(handles.TryGetValue(function, out nint handle))
                return handle;
            handles[function] = 0;
            KnownMethod? method = Identify(function);
            if(method is null)
                return 0;
            method.Functions.Add(function);
            return handles[function] = method.IsMeasured ? Handle(function, method) : 0;
        }
    }

    public MethodKey[] Measured()
    {
        lock(access)
            return methods.Values.Where(method => method.IsMeasured).Select(method => method.Key).ToArray();
    }

    public MethodChange ChooseAgain()
    {
        lock(access)
        {
            List<MethodKey> added = new();
            List<MethodKey> removed = new();
            foreach(KnownMethod method in methods.Values)
            {
                bool isMeasured = feed.Accepts(method.Facts.Method);
                if(isMeasured == method.IsMeasured)
                    continue;
                method.IsMeasured = isMeasured;
                foreach(nint function in method.Functions)
                    handles[function] = isMeasured ? Handle(function, method) : 0;
                (isMeasured ? added : removed).Add(method.Key);
            }

            return new MethodChange(added.ToArray(), removed.ToArray());
        }
    }

    private KnownMethod? Identify(nint function)
    {
        HResult<FunctionInfo> found = info.GetFunctionInfo(new FunctionId(function));
        if(!found.Error.IsOK)
            return null;
        ModuleId module = found.Result.ModuleId;
        string assembly = Assembly(module);
        if(!assemblies.Any(prefix => assembly.StartsWith(prefix, StringComparison.Ordinal)))
            return null;
        MethodKey key = new(module.Value, found.Result.Token.Value);
        if(!methods.TryGetValue(key, out KnownMethod? method))
        {
            MethodFacts facts = reader.Read(module, new MdMethodDef(found.Result.Token));
            method = new KnownMethod(key, facts) { IsMeasured = feed.Accepts(facts.Method) };
            methods.Add(key, method);
        }

        return method;
    }

    private string Assembly(ModuleId module)
    {
        if(modules.TryGetValue(module.Value, out string? assembly))
            return assembly;
        HResult<ModuleInfoWithName> found = info.GetModuleInfo(module);
        assembly = found.Error.IsOK ? info.GetAssemblyInfo(found.Result.AssemblyId).Result.AssemblyName : "";
        modules.Add(module.Value, assembly);
        return assembly;
    }

    private nint Handle(nint function, KnownMethod method)
    {
        int id = names.Add(method.NamedKey, method.Facts.Method.Name);
        return (nint)MethodHandle.Create(function, id, method.IsAsyncBody);
    }
}
