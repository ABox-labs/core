namespace ABox.Profiler.Kernel.Methods;

internal sealed class KnownMethod(MethodKey key, MethodFacts facts)
{
    public MethodKey Key { get; } = key;

    public MethodFacts Facts { get; } = facts;

    public bool IsAsyncBody => Facts.AsyncMethod != 0;

    public MethodKey NamedKey => IsAsyncBody ? Key with { Token = Facts.AsyncMethod } : Key;

    public bool IsMeasured { get; set; }

    public List<nint> Functions { get; } = new();
}
