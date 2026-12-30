using System.Reflection;
using ABox.Composition.Installers.Detection;
using ABox.Types.Scan;

namespace ABox.Composition.Installers;

internal sealed class InstallPlan
{
    private readonly HashSet<Type> excluded;

    internal InstallPlan(IReadOnlyCollection<Assembly> apps, IReadOnlyCollection<Type> selected, HashSet<Type> excluded)
    {
        this.excluded = excluded;
        Installers = [.. InstallerAssemblies.Of(apps).SelectMany(InstallersOf)
            .Concat(selected.Where(type => !Excludes(type)).SelectMany(type => InstallersOfReferences(type).Append(Create(type))))];
        Assemblies = [.. InstallerAssemblies.Of([.. apps, .. selected.Select(type => type.Assembly)])
            .Where(assembly => apps.Contains(assembly) || TypesOf(assembly).Any())];
    }

    internal IReadOnlyList<Installer> Installers { get; }

    internal IReadOnlyList<Assembly> Assemblies { get; }

    private bool Excludes(Type installer)
    {
        return excluded.Contains(installer);
    }

    internal TypeScope Scope()
    {
        return new TypeScope(Assemblies, Assemblies.SelectMany(LoadedTypes.Of).Select(type => type.Namespace).OfType<string>(), []);
    }

    private IEnumerable<Installer> InstallersOfReferences(Type installer)
    {
        return InstallerAssemblies.Of([installer.Assembly])
            .Where(assembly => assembly != installer.Assembly)
            .SelectMany(InstallersOf);
    }

    private IEnumerable<Installer> InstallersOf(Assembly assembly)
    {
        return TypesOf(assembly)
            .Select(Create)
            .OrderBy(installer => installer.Order)
            .ThenBy(installer => installer.GetType().FullName, StringComparer.Ordinal);
    }

    private IEnumerable<Type> TypesOf(Assembly assembly)
    {
        return LoadedTypes.Of(assembly)
            .Where(type => typeof(Installer).IsAssignableFrom(type) && !type.IsAbstract && !Excludes(type));
    }

    private static Installer Create(Type type)
    {
        return type.GetConstructor(Type.EmptyTypes) is null || type.ContainsGenericParameters
            ? throw new InvalidOperationException($"The installer {type.FullName} needs a public constructor with no parameters, and no type parameters.")
            : (Installer)Activator.CreateInstance(type)!;
    }
}
