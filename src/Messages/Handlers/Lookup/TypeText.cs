namespace ABox.Messages.Handlers.Lookup;

internal static class TypeText
{
    internal static string Of(Type type)
    {
        if(!type.IsGenericType)
        {
            return type.Name;
        }
        int tick = type.Name.IndexOf('`');
        string bare = tick < 0 ? type.Name : type.Name.Substring(0, tick);
        Type[] arguments = type.GetGenericArguments();
        return type.IsGenericTypeDefinition
            ? $"{bare}<{new string(',', arguments.Length - 1)}>"
            : $"{bare}<{string.Join(", ", arguments.Select(Of))}>";
    }
}
