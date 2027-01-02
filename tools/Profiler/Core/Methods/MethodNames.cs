namespace ABox.Profiler.Methods;

internal sealed class MethodNames
{
    private readonly List<string> names = new();

    public int Add(KnownMethod method)
    {
        lock(names)
        {
            names.Add($"{method.Assembly}\t{method.Facts.Name}");
            return names.Count - 1;
        }
    }

    public string[] All()
    {
        lock(names)
            return names.ToArray();
    }
}
