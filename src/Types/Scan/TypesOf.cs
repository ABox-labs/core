using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using ABox.Types.Generics;
using ABox.Types.Scan.Implementations;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Types.Scan;

public sealed class TypesOf
{
    private readonly ConcurrentDictionary<Type, IReadOnlyList<ServiceImplementation>> found = new();
    private readonly Lazy<IReadOnlyList<Type>> concrete;
    private readonly Lazy<IReadOnlyList<Type>> closeArguments;

    public TypesOf(TypeScope scope)
    {
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        concrete = new(() => [.. scope.Assemblies.SelectMany(LoadedTypes.Of).Where(IsConcrete)]);
        closeArguments = new(() => [.. scope.CloseArguments.Concat(scope.Assemblies.SelectMany(AutoCloseTypesOf)).Distinct()]);
        Registrations = new TypeRegistrations(this);
    }

    public TypeScope Scope { get; }

    public IReadOnlyList<Type> Declared => [.. concrete.Value.Where(type => !type.ContainsGenericParameters)];

    internal TypeRegistrations Registrations { get; }

    public IReadOnlyList<ServiceImplementation> Of(Type baseType)
    {
        return found.GetOrAdd(baseType ?? throw new ArgumentNullException(nameof(baseType)), Find);
    }

    public static TypesOf? In(IServiceCollection services)
    {
        return services.Where(d => !d.IsKeyedService).Select(d => d.ImplementationInstance).OfType<TypesOf>().LastOrDefault();
    }

    internal static Type? ServiceOf(Type type, Type baseType)
    {
        if(!baseType.IsGenericTypeDefinition)
        {
            return baseType.IsAssignableFrom(type) && type != baseType ? baseType : null;
        }
        return ClosedBase.Of(type, baseType) ?? ClosedBase.InterfaceOf(type, baseType);
    }

    private IReadOnlyList<ServiceImplementation> Find(Type baseType)
    {
        return [.. concrete.Value
            .Where(type => ServiceOf(type, baseType) is not null)
            .SelectMany(type => type.IsGenericTypeDefinition ? OpenGenerics.CloseOver(type, closeArguments.Value).Prepend(type) : [type])
            .Select(type => ServiceOf(type, baseType) is { } service ? new ServiceImplementation(service, type) : null)
            .OfType<ServiceImplementation>()];
    }

    private static IEnumerable<Type> AutoCloseTypesOf(Assembly assembly)
    {
        return assembly.GetCustomAttributes<AutoCloseAttribute>()
            .Select(attribute => attribute.Type)
            .OfType<Type>()
            .Concat(LoadedTypes.Of(assembly).Where(IsAutoClose));
    }

    private static bool IsAutoClose(Type type)
    {
        return !type.IsAbstract
            && !type.ContainsGenericParameters
            && type.GetInterfaces().Prepend(type).Any(marked => marked.IsDefined(typeof(AutoCloseAttribute), inherit: true));
    }

    private static bool IsConcrete(Type type)
    {
        return !type.IsAbstract && type.IsClass && !type.IsDefined(typeof(CompilerGeneratedAttribute));
    }
}
