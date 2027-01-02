using System.Diagnostics;
using System.Runtime.CompilerServices;
using ABox.Profiler.Kernel.Events;
using ABox.Profiler.Kernel.Listeners;
using ABox.Profiler.Kernel.Methods;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Kernel.Calls;

internal sealed unsafe class CallRecorder
{
    private const int Alignment = sizeof(long);

    [ThreadStatic]
    private static CallThread* current;

    private readonly long begin = Stopwatch.GetTimestamp();
    private readonly Metric[] metrics;
    private readonly MethodNames names;
    private readonly Feed<CallEnded> ended;
    private readonly Feed<CallContinued> continued;
    private readonly Feed<ObjectAllocated> allocated;
    private readonly int valuesSize;
    private int run;
    private int threads;
    private long mismatches;
    private CallThread* first;

    public CallRecorder(Listener[] listeners, Metric[] metrics, MethodNames names)
    {
        this.metrics = metrics;
        this.names = names;
        ended = new Feed<CallEnded>(listeners, metrics);
        continued = new Feed<CallContinued>(listeners, metrics);
        allocated = new Feed<ObjectAllocated>(listeners, metrics);
        foreach(Metric metric in metrics)
        {
            metric.Offset = valuesSize;
            valuesSize += (metric.Size + Alignment - 1) / Alignment * Alignment;
        }
    }

    public bool IsOn => (run & 1) == 1;

    public bool UsesAllocations => allocated.IsUsed;

    public long Mismatches => mismatches;

    public void Switch(bool isOn)
    {
        if(isOn != IsOn)
            run++;
    }

    public void Enter(MethodHandle* method)
    {
        CallThread* thread = Current();
        if(thread == null)
            return;
        CallFrame* frame = method->IsAsyncBody ? EnterAsyncBody(thread, method->Id) : thread->Push(FrameKind.Call, Child(thread->Node, method->Id));
        frame->Method = method;
        frame->Start = Stopwatch.GetTimestamp();
    }

    public void Leave(MethodHandle* method)
    {
        if(!IsOn)
            return;
        long now = Stopwatch.GetTimestamp();
        CallThread* thread = Current();
        if(thread == null || thread->Depth == 0)
            return;
        if(thread->Top->Method == method || LeaveLostCalls(thread, method, now))
            Pop(thread, now);
    }

    public void StartUnwind(nint function)
    {
        CallThread* thread = Current();
        if(thread != null)
            thread->StartUnwind(function);
    }

    public void EndUnwind(bool isCaught)
    {
        CallThread* thread = Current();
        if(thread == null)
            return;
        nint function = thread->EndUnwind();
        if(!isCaught && function != 0 && thread->Depth > 0 && thread->Top->Method != null && thread->Top->Method->Function == function)
            Pop(thread, Stopwatch.GetTimestamp());
    }

    public void Allocate(long bytes)
    {
        CallThread* thread = Current();
        if(thread != null && thread->Depth > 0)
            allocated.Record(new ObjectAllocated(bytes), CallNode.Values(thread->Node));
    }

    public CallNode* CurrentNode()
    {
        CallThread* thread = Current();
        return thread == null ? null : thread->Node;
    }

    public bool Continue(int asyncCall, CallNode* node, long waited)
    {
        CallThread* thread = Current();
        if(thread == null)
            return false;
        CallNode* same = SamePath(thread, node);
        if(same != thread->Root)
            continued.Record(new CallContinued(waited), CallNode.Values(same));
        CallFrame* frame = thread->Push(FrameKind.Continuation, same);
        frame->AsyncCall = asyncCall;
        frame->Start = Stopwatch.GetTimestamp();
        return true;
    }

    public void EndContinuation(int asyncCall)
    {
        CallThread* thread = Current();
        if(thread == null)
            return;
        int index = thread->Depth - 1;
        while(index >= 0 && thread->Frame(index)->AsyncCall != asyncCall)
            index--;
        if(index >= 0)
            PopTo(thread, index, Stopwatch.GetTimestamp());
    }

    public CallTree ReadTree()
    {
        CloseRunningCalls();
        CallNode* all = CallNode.Create(CallNode.Root, null, valuesSize);
        for(CallThread* thread = first; thread != null; thread = thread->Next)
            Merge(all, thread->Root);
        return new CallTree(all, names);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private CallThread* Current()
    {
        int now = run;
        if((now & 1) == 0)
            return null;
        CallThread* thread = current;
        if(thread == null)
            thread = NewThread();
        if(thread->Run != now)
            thread->Restart(now);
        return thread;
    }

    private CallThread* NewThread()
    {
        CallThread* thread = CallThread.Create(Interlocked.Increment(ref threads), valuesSize);
        fixed(CallThread** head = &first)
        {
            nint old;
            do
            {
                old = (nint)first;
                thread->Next = (CallThread*)old;
            }
            while(Interlocked.CompareExchange(ref *(nint*)head, (nint)thread, old) != old);
        }

        return current = thread;
    }

    private CallNode* Child(CallNode* parent, int method)
    {
        return CallNode.Child(parent, method, valuesSize);
    }

    private CallFrame* EnterAsyncBody(CallThread* thread, int method)
    {
        CallFrame* top = thread->Top;
        bool isKnown = top != null && top->Kind is FrameKind.Call or FrameKind.Continuation && top->Node->Method == method;
        if(isKnown)
            return thread->Push(FrameKind.AsyncBody, top->Node);
        CallNode* node = Child(Child(thread->Root, CallNode.UnknownCaller), method);
        return thread->Push(FrameKind.LostContinuation, node);
    }

    private CallNode* SamePath(CallThread* thread, CallNode* node)
    {
        return node->Parent == null ? thread->Root : Child(SamePath(thread, node->Parent), node->Method);
    }

    private bool LeaveLostCalls(CallThread* thread, MethodHandle* method, long now)
    {
        int index = thread->Depth - 1;
        while(index >= 0 && thread->Frame(index)->Kind == FrameKind.Continuation)
            index--;
        if(index < 0 || thread->Frame(index)->Method != method)
            Interlocked.Increment(ref mismatches);
        while(index >= 0 && thread->Frame(index)->Method != method)
            index--;
        if(index < 0)
            return false;
        PopTo(thread, index + 1, now);
        return true;
    }

    private void PopTo(CallThread* thread, int depth, long now)
    {
        while(thread->Depth > depth)
            Pop(thread, now);
    }

    private void Pop(CallThread* thread, long now)
    {
        CallFrame* frame = thread->Top;
        thread->Depth--;
        CallFrame* caller = thread->Top;
        if(frame->Kind == FrameKind.AsyncBody)
        {
            caller->Children += frame->Children;
            caller->OtherPaths += frame->OtherPaths;
            return;
        }

        long time = now - frame->Start;
        bool isCall = frame->Kind == FrameKind.Call;
        if(caller != null)
        {
            caller->Children += time;
            caller->OtherPaths += isCall ? frame->OtherPaths : time;
        }

        if(frame->Node == thread->Root)
            return;
        CallEnded call = new(frame->Node->Method, thread->Number, frame->Start - begin, time - frame->OtherPaths, time - frame->Children, !isCall);
        ended.Record(call, CallNode.Values(frame->Node));
    }

    private void CloseRunningCalls()
    {
        long now = Stopwatch.GetTimestamp();
        for(CallThread* thread = first; thread != null; thread = thread->Next)
        {
            if(thread->Run == run - 1)
                PopTo(thread, 0, now);
        }
    }

    private void Merge(CallNode* into, CallNode* from)
    {
        foreach(Metric metric in metrics)
            metric.Merge(CallNode.Values(into), CallNode.Values(from));
        for(CallNode* child = from->FirstChild; child != null; child = child->NextSibling)
            Merge(Child(into, child->Method), child);
    }
}
