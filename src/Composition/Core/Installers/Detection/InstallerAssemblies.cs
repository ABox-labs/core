using System.Reflection;

namespace ABox.Composition.Installers.Detection;

internal static class InstallerAssemblies
{
    internal static IReadOnlyList<Assembly> Of(IEnumerable<Assembly> starts)
    {
        List<Assembly> dependenciesFirst = [];
        HashSet<Assembly> visited = [];
        foreach(Assembly start in starts)
        {
            Visit(start, visited, dependenciesFirst);
        }
        return dependenciesFirst;
    }

    private static void Visit(Assembly assembly, HashSet<Assembly> visited, List<Assembly> dependenciesFirst)
    {
        if(!visited.Add(assembly))
        {
            return;
        }
        foreach(string name in ReferencesOf(assembly).OrderBy(name => name, StringComparer.Ordinal))
        {
            if(LoadIfInOutput(name) is { } reference)
            {
                Visit(reference, visited, dependenciesFirst);
            }
        }
        dependenciesFirst.Add(assembly);
    }

    private static Assembly? LoadIfInOutput(string name)
    {
        try
        {
            return Assembly.Load(new AssemblyName(name));
        }
        catch(FileNotFoundException)
        {
            return null;
        }
    }

    private static IReadOnlyList<string> ReferencesOf(Assembly assembly)
    {
        return assembly.GetCustomAttribute<InstallerReferencesAttribute>()?.Assemblies ?? [];
    }
}
