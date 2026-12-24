namespace ABox.TypeScan.Generics;

public static class ClosedBase
{
    public static Type? Of(Type type, Type definition)
    {
        return type.BaseType is { } baseType ? OfSelfOrBase(baseType, definition) : null;
    }

    public static Type? OfSelfOrBase(Type type, Type definition)
    {
        for(Type? current = type; current is not null; current = current.BaseType)
        {
            if(current.IsGenericType && current.GetGenericTypeDefinition() == definition)
            {
                return current;
            }
        }
        return null;
    }

    public static Type? InterfaceOf(Type type, Type definition)
    {
        return type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition);
    }
}
