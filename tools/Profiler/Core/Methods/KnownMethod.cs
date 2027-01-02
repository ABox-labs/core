namespace ABox.Profiler.Methods;

internal sealed class KnownMethod(MethodKey key, string assembly, MethodFacts facts)
{
    public MethodKey Key { get; } = key;

    public string Assembly { get; } = assembly;

    public MethodFacts Facts { get; } = facts;

    public int? Id { get; set; }

    public bool IsMeasured { get; set; }

    public List<nint> Functions { get; } = new();
}
