namespace ABox.Messages.Messages;

internal static class TypeLineage
{
    internal static IEnumerable<Type> Of(Type type)
    {
        for(Type? current = type; current is not null; current = current.BaseType)
        {
            yield return current;
        }
        foreach(Type? contract in type.GetInterfaces())
        {
            yield return contract;
        }
    }
}
