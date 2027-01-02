using System.Reflection;

namespace ABox.Profiler.Kernel.Parts;

internal sealed class PartCatalog(params object[] services)
{
    private readonly Dictionary<Type, object> parts = services.ToDictionary(service => service.GetType());

    public T[] Create<T>(string[] names)
    {
        Type[] all = typeof(T).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(T))).OrderBy(type => type.Name, StringComparer.Ordinal).ToArray();
        IEnumerable<Type> chosen = names.Length == 0
            ? all.Where(type => type.IsDefined(typeof(DefaultAttribute)))
            : names.Select(name => Named(all, name));
        return chosen.Select(type => (T)Get(type)).ToArray();
    }

    public T[] Used<T>()
    {
        return parts.Values.OfType<T>().ToArray();
    }

    private static Type Named(Type[] all, string name)
    {
        return Array.Find(all, type => PartName.Of(type) == name)
            ?? throw new ArgumentException($"'{name}' does not exist. Use: {string.Join(", ", all.Select(PartName.Of))}.");
    }

    private object Get(Type type)
    {
        if(parts.TryGetValue(type, out object? part))
            return part;
        ConstructorInfo constructor = type.GetConstructors().Single();
        part = constructor.Invoke(constructor.GetParameters().Select(parameter => Get(parameter.ParameterType)).ToArray());
        parts.Add(type, part);
        return part;
    }
}
