using ABox.Profiler.Kernel.Events;

namespace ABox.Profiler.Kernel.Methods;

internal sealed record MethodFacts(MethodCompiled Method, int AsyncMethod = 0);
