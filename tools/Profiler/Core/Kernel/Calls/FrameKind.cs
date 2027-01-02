namespace ABox.Profiler.Kernel.Calls;

internal enum FrameKind
{
    Call,
    AsyncBody,
    Continuation,
    LostContinuation,
}
