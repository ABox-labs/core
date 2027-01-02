using System.Diagnostics;

namespace Profiler.Tests;

internal sealed class Recording: IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("abox-profiler-").FullName;
    private readonly Process process;

    private Recording(string[] options, bool isRepeating)
    {
        string[] arguments = isRepeating ? [StopFile] : [];
        ProcessStartInfo start = new("dotnet", [App("ABox.Profiler.Runner"), "--output", folder, "--assemblies", "KnownWork", .. options, "--", "dotnet", App("KnownWork"), .. arguments]);
        start.RedirectStandardOutput = true;
        process = Process.Start(start)!;
        process.BeginOutputReadLine();
    }

    private string StopFile => Path.Combine(folder, "stop");

    public static RecordedTree Run(params string[] options)
    {
        using Recording recording = new(options, isRepeating: false);
        return recording.Finish("profile-*.tsv");
    }

    public static Recording StartRepeating(params string[] options)
    {
        return new Recording(options, isRepeating: true);
    }

    public void Command(string text)
    {
        SpinWait.SpinUntil(() => Directory.GetDirectories(folder).Length == 1, TimeSpan.FromSeconds(30));
        Thread.Sleep(1000);
        File.WriteAllText(Path.Combine(Directory.GetDirectories(folder)[0], "control.txt"), text);
        Thread.Sleep(1000);
    }

    public RecordedTree Stop()
    {
        Command("off");
        File.WriteAllText(StopFile, "");
        return Finish("profile-*.1.tsv");
    }

    public void Dispose()
    {
        if(!process.HasExited)
            process.Kill(entireProcessTree: true);
        process.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    private RecordedTree Finish(string pattern)
    {
        Assert.That(process.WaitForExit(TimeSpan.FromMinutes(1)), Is.True, "The app did not stop.");
        return RecordedTree.Read(Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Single());
    }

    private static string App(string name)
    {
        DirectoryInfo output = new(AppContext.BaseDirectory);
        return Path.Combine(output.Parent!.Parent!.FullName, name, output.Name, $"{name}.dll");
    }
}
