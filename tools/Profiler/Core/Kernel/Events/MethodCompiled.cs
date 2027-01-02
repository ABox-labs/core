namespace ABox.Profiler.Kernel.Events;

internal readonly record struct MethodCompiled(string Name, bool IsEntryPoint, bool IsSmallMember);
