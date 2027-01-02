namespace ABox.Profiler.Kernel.Parts;

internal static class PartName
{
    public static string Of(Type type)
    {
        return string.Concat(type.Name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? $"-{letter}" : $"{letter}")).ToLowerInvariant();
    }
}
