using System.Reflection;

namespace ABox.TypeScan.Types;

public static class LoadedTypes
{
    public static IEnumerable<Type> Of(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch(ReflectionTypeLoadException e)
        {
            return e.Types.OfType<Type>();
        }
    }
}
