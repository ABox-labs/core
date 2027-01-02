using ABox.Profiler.Methods;

namespace ABox.Profiler;

internal sealed record Settings(
    bool IsOnAtStart,
    string[] Assemblies,
    MethodChoice Methods,
    string[] Details,
    string[] Metrics,
    string Output,
    string Control)
{
    public static Settings Read()
    {
        return new Settings(
            Value("START") != "off",
            List("ASSEMBLIES"),
            Enum.TryParse(Value("METHODS"), true, out MethodChoice methods) ? methods : MethodChoice.Entry,
            List("DETAIL"),
            List("METRICS"),
            Path.Combine(Value("OUTPUT"), $"profile-{Environment.ProcessId}"),
            Value("CONTROL"));
    }

    private static string[] List(string name)
    {
        return Value(name).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string Value(string name)
    {
        return Environment.GetEnvironmentVariable($"ABOX_PROFILER_{name}") ?? "";
    }
}
