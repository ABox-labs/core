using System.Globalization;

namespace ABox.TypeScan.Generics;

public static class OpenGenerics
{
    public static Type? Unify(Type openImplementation, Type service)
    {
        return service.ContainsGenericParameters
            ? null
            : Implemented(openImplementation)
                .Select(candidate => Solve(openImplementation, candidate, service))
                .FirstOrDefault(closed => closed is not null);
    }

    public static Type? Solve(Type openImplementation, Type pattern, Type actual)
    {
        return Arguments(openImplementation, pattern, actual) is { } arguments ? Close(openImplementation, arguments) : null;
    }

    public static IEnumerable<Type> ForArgument(Type openImplementation, Type pattern, Type argument)
    {
        return ArgumentShapesOf(pattern, argument)
            .Select(shape => Solve(openImplementation, pattern, shape))
            .OfType<Type>();
    }

    public static IReadOnlyList<Type> ArgumentShapesOf(Type pattern, Type argument)
    {
        if(pattern.IsGenericParameter)
        {
            return [argument];
        }
        if(!pattern.IsGenericType)
        {
            return [];
        }
        Type definition = pattern.GetGenericTypeDefinition();
        return ClosedBase.OfSelfOrBase(argument, definition) is { } closed
            ? [closed]
            : [.. argument.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)];
    }

    public static Type[]? Arguments(Type openImplementation, Type pattern, Type actual)
    {
        Type[] parameters = openImplementation.GetGenericArguments();
        Dictionary<Type, Type> map = new Dictionary<Type, Type>();
        if(!Match(pattern, actual, map) || parameters.Any(p => !map.ContainsKey(p)))
        {
            return null;
        }
        return [.. parameters.Select(p => map[p])];
    }

    public static string? Unmet(Type definition, IReadOnlyList<Type> arguments)
    {
        return ConstraintTypeArguments.Unmet(definition.GetGenericArguments(), arguments);
    }

    public static bool UsesEachParameter(Type definition, Type pattern)
    {
        HashSet<Type> used = new HashSet<Type>();
        AddParameters(pattern, used);
        return definition.GetGenericArguments().All(used.Contains);
    }

    public static Type? Close(Type definition, IReadOnlyList<Type> arguments)
    {
        Type[] parameters = definition.GetGenericArguments();
        if(parameters.Length != arguments.Count || !ConstraintTypeArguments.Meet(parameters, arguments))
        {
            return null;
        }
        try
        {
            return definition.MakeGenericType([.. arguments]);
        }
        catch(ArgumentException)
        {
            return null;
        }
    }

    public static IEnumerable<Type> Implemented(Type type)
    {
        for(Type? current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            yield return current;
        }
        foreach(Type? contract in type.GetInterfaces())
        {
            yield return contract;
        }
    }

    public static string NameOf(Type definition)
    {
        if(!definition.IsGenericType)
        {
            return definition.FullName ?? definition.Name;
        }
        Type[] arguments = definition.GetGenericArguments();
        List<string> names = new List<string>();
        int used = 0;
        foreach(Type type in OuterFirst(definition))
        {
            int tick = type.Name.IndexOf('`');
            int own = tick < 0 ? 0 : ArityOf(type.Name.Substring(tick + 1));
            string bare = tick < 0 ? type.Name : type.Name.Substring(0, tick);
            IEnumerable<string> parameters = arguments.Skip(used).Take(own).Select(a => a.Name);
            names.Add(own == 0 ? bare : $"{bare}<{string.Join(", ", parameters)}>");
            used += own;
        }
        string space = string.IsNullOrEmpty(definition.Namespace) ? "" : definition.Namespace + ".";
        return space + string.Join(".", names);
    }

    internal static IEnumerable<Type> CloseOver(Type definition, IReadOnlyList<Type> candidates)
    {
        IEnumerable<Type[]> choices = [[]];
        foreach(Type? parameter in definition.GetGenericArguments())
        {
            List<Type> fits = ConstraintTypeArguments.For(parameter, candidates).ToList();
            choices = [.. choices.SelectMany(chosen => fits.Select(fit => (Type[])[.. chosen, fit]))];
        }
        return choices.Select(arguments => Close(definition, arguments)).OfType<Type>();
    }

    private static int ArityOf(string text)
    {
        return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private static IEnumerable<Type> OuterFirst(Type type)
    {
        List<Type> chain = new List<Type>();
        for(Type? current = type; current is not null; current = current.DeclaringType)
        {
            chain.Insert(0, current);
        }
        return chain;
    }

    private static void AddParameters(Type type, HashSet<Type> used)
    {
        if(type.IsGenericParameter)
        {
            used.Add(type);
        }
        else if(type.IsGenericType)
        {
            foreach(Type? argument in type.GetGenericArguments())
            {
                AddParameters(argument, used);
            }
        }
        else if(type.HasElementType)
        {
            AddParameters(type.GetElementType()!, used);
        }
    }

    private static bool Match(Type pattern, Type actual, Dictionary<Type, Type> map)
    {
        if(pattern.IsGenericParameter)
        {
            if(map.TryGetValue(pattern, out Type? bound))
            {
                return bound == actual;
            }
            map[pattern] = actual;
            return true;
        }
        if(!pattern.ContainsGenericParameters)
        {
            return pattern == actual;
        }
        if(!pattern.IsGenericType || !actual.IsConstructedGenericType
            || pattern.GetGenericTypeDefinition() != actual.GetGenericTypeDefinition())
        {
            return false;
        }
        Type[] patternArguments = pattern.GetGenericArguments();
        Type[] actualArguments = actual.GetGenericArguments();
        for(int i = 0; i < patternArguments.Length; i++)
        {
            if(!Match(patternArguments[i], actualArguments[i], map))
            {
                return false;
            }
        }
        return true;
    }
}
