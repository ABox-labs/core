using System.Diagnostics;

namespace Profiler.Tests;

internal sealed class Recording: IDisposable
{
    private const string StopFile = "stop";

    private readonly string folder = Directory.CreateTempSubdirectory("abox-profiler-").FullName;
    private readonly Process process;

    private Recording(string[] options, params string[] arguments)
    {
        ProcessStartInfo start = new("dotnet", [App("ABox.Profiler.Runner"), "--output", folder, "--assemblies", "KnownWork", .. options, "--", "dotnet", App("KnownWork"), .. arguments.Select(argument => argument == StopFile ? Path.Combine(folder, StopFile) : argument)]);
        start.RedirectStandardOutput = true;
        process = Process.Start(start)!;
        process.BeginOutputReadLine();
    }

    public static RecordedReport Run(params string[] options)
    {
        return RunWith([], options);
    }

    public static RecordedReport RunWith(string[] arguments, params string[] options)
    {
        return RunFor("profile-*.txt", arguments, options);
    }

    public static RecordedReport RunFor(string file, string[] arguments, params string[] options)
    {
        using Recording recording = new(options, arguments);
        return recording.Finish(file);
    }

    public static Recording StartRepeating(params string[] options)
    {
        return new Recording([.. options, "--reporters", "all-paths"], StopFile);
    }

    public void Command(string text)
    {
        SpinWait.SpinUntil(() => Directory.GetDirectories(folder).Length == 1, TimeSpan.FromSeconds(30));
        Thread.Sleep(1000);
        File.WriteAllText(Path.Combine(Directory.GetDirectories(folder)[0], "control.txt"), text);
        Thread.Sleep(1000);
    }

    public RecordedReport Stop()
    {
        Command("off");
        File.WriteAllText(Path.Combine(folder, StopFile), "");
        return Finish("profile-*.1.txt");
    }

    public void Dispose()
    {
        if(!process.HasExited)
            process.Kill(entireProcessTree: true);
        process.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    private RecordedReport Finish(string pattern)
    {
        Assert.That(process.WaitForExit(TimeSpan.FromMinutes(1)), Is.True, "The app did not stop.");
        return new RecordedReport(File.ReadAllText(Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Single()));
    }

    private static string App(string name)
    {
        DirectoryInfo output = new(AppContext.BaseDirectory);
        return Path.Combine(output.Parent!.Parent!.FullName, name, output.Name, $"{name}.dll");
    }
}
