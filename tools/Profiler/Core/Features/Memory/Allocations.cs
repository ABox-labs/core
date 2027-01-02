using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Features.Memory;

internal sealed class Allocations(AllocatedObjects objects): Reporter
{
    private const int Shown = 20;

    public override void Write(CallTree tree, TextWriter writer)
    {
        writer.WriteLine($"{"bytes",14} {"objects",12}  method");
        foreach(IGrouping<string, CallPath> method in tree.Methods.OrderByDescending(paths => objects.Of(paths).Bytes).Take(Shown))
        {
            AllocatedMemory memory = objects.Of(method);
            writer.WriteLine($"{memory.Bytes,14} {memory.Objects,12}  {method.Key}");
        }
    }
}
