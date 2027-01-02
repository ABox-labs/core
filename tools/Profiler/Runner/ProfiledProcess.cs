using System.Diagnostics;

namespace ABox.Profiler.Runner;

internal sealed class ProfiledProcess(RunOptions options)
{
    private const string ProfilerId = "{3D2F1A54-7B0C-4E0B-9C55-0C4B4E6F2A11}";

    public string ControlFile { get; } = Path.Combine(options.Output, "control.txt");

    public async Task<int> RunAsync()
    {
        Directory.CreateDirectory(options.Output);
        ProcessStartInfo start = new(options.Command[0], options.Command[1..]);
        foreach(KeyValuePair<string, string> setting in options.Settings.Concat(Connection()))
            start.Environment[setting.Key] = setting.Value;
        using Process process = Process.Start(start) ?? throw new InvalidOperationException($"'{options.Command[0]}' did not start.");
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    private Dictionary<string, string> Connection()
    {
        string extension = OperatingSystem.IsWindows() ? "dll" : "so";
        return new Dictionary<string, string>
        {
            ["CORECLR_ENABLE_PROFILING"] = "1",
            ["CORECLR_PROFILER"] = ProfilerId,
            ["CORECLR_PROFILER_PATH"] = Path.Combine(AppContext.BaseDirectory, "profiler", $"ABox.Profiler.{extension}"),
            ["DOTNET_TailCallOpt"] = "0",
            ["ABOX_PROFILER_OUTPUT"] = options.Output,
            ["ABOX_PROFILER_CONTROL"] = ControlFile,
        };
    }
}
