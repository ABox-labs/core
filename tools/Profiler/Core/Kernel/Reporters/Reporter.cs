using ABox.Profiler.Kernel.Calls;

namespace ABox.Profiler.Kernel.Reporters;

internal abstract class Reporter
{
    public abstract void Write(CallTree tree, TextWriter writer);
}
