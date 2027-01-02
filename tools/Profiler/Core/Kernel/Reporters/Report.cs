using System.Text;
using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Parts;

namespace ABox.Profiler.Kernel.Reporters;

internal sealed class Report(Reporter[] reporters, CallRecorder recorder)
{
    public void Write(string path)
    {
        using CallTree tree = recorder.ReadTree();
        if(tree.Paths.Count == 0)
            return;
        using StreamWriter writer = new(path, false, new UTF8Encoding(false)) { NewLine = "\n" };
        writer.WriteLine($"{Path.GetFileName(path)}: {tree.Paths.Count} paths, {recorder.Mismatches} mismatches");
        foreach(Reporter reporter in reporters)
        {
            writer.WriteLine();
            writer.WriteLine($"== {PartName.Of(reporter.GetType())} ==");
            reporter.Write(tree, writer);
        }
    }
}
