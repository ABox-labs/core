namespace ABox.Profiler.Kernel.Events;

internal readonly record struct CallEnded(int Method, int Thread, long Start, long Total, long Own, bool IsContinuation);
