namespace ABox.Profiler;

internal sealed record Settings(bool IsOnAtStart, string[] Assemblies, string[] Listeners, string[] Reporters, string Output, string Control)
{
    public string[] Names { get; set; } = List("NAMES");

    public static Settings Read()
    {
        return new Settings(
            Value("START") != "off",
            List("ASSEMBLIES"),
            List("LISTENERS"),
            List("REPORTERS"),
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
