namespace ABox.Profiler.Runner;

internal sealed record RunOptions(Dictionary<string, string> Settings, string Output, string[] Command)
{
    private const string Prefix = "ABOX_PROFILER_";

    public static RunOptions? Parse(string[] arguments)
    {
        int end = Array.IndexOf(arguments, "--");
        string[] options = end < 0 ? arguments : arguments[..end];
        string[] command = end < 0 ? [] : arguments[(end + 1)..];
        if(command.Length == 0 || options.Length % 2 != 0)
            return null;

        string output = Path.Combine("artifacts", "profile");
        Dictionary<string, string> settings = new() { [$"{Prefix}ASSEMBLIES"] = "ABox." };
        foreach(string[] option in options.Chunk(2))
        {
            if(option[0] == "--output")
                output = option[1];
            else if(option[0] is "--assemblies" or "--listeners" or "--names" or "--reporters" or "--start")
                settings[Prefix + option[0][2..].ToUpperInvariant()] = option[1];
            else
                return null;
        }

        return new RunOptions(settings, Path.GetFullPath(Path.Combine(output, $"{DateTime.Now:yyyyMMdd-HHmmss}")), command);
    }
}
