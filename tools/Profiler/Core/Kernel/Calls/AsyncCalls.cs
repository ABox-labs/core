using System.Collections.Concurrent;
using System.Diagnostics;

namespace ABox.Profiler.Kernel.Calls;

internal sealed unsafe class AsyncCalls(CallRecorder recorder)
{
    private const int Unknown = 0;

    [ThreadStatic]
    private static Stack<int>? running;

    private readonly ConcurrentDictionary<int, WaitingCall> waiting = new();

    public void StartFirstWait(int call)
    {
        CallNode* node = recorder.CurrentNode();
        if(node != null)
            waiting[call] = new WaitingCall(node, Stopwatch.GetTimestamp());
    }

    public void Continue(int call)
    {
        bool isKnown = waiting.TryGetValue(call, out WaitingCall? wait)
            && recorder.Continue(call, wait.Node, Stopwatch.GetTimestamp() - wait.Start);
        running ??= new Stack<int>();
        running.Push(isKnown ? call : Unknown);
    }

    public void EndPart()
    {
        if(running is null || !running.TryPop(out int call) || call == Unknown)
            return;
        recorder.EndContinuation(call);
        if(waiting.TryGetValue(call, out WaitingCall? wait))
            wait.Start = Stopwatch.GetTimestamp();
    }

    public void Complete(int call)
    {
        waiting.TryRemove(call, out _);
    }
}
