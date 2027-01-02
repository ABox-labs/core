namespace ABox.Profiler.Kernel.Methods;

internal sealed class MethodNames
{
    private readonly Dictionary<MethodKey, int> ids = new();
    private readonly List<string> names = new();

    public int Add(MethodKey key, string name)
    {
        lock(names)
        {
            if(ids.TryGetValue(key, out int id))
                return id;
            names.Add(name);
            ids.Add(key, names.Count - 1);
            return names.Count - 1;
        }
    }

    public string Of(int id)
    {
        lock(names)
            return names[id];
    }
}
