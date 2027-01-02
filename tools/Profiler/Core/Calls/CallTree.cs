using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ABox.Profiler.Methods;
using ABox.Profiler.Metrics;

namespace ABox.Profiler.Calls;

internal static unsafe class CallTree
{
    private static readonly long begin = Stopwatch.GetTimestamp();
    private static Metric[] metrics = [];
    private static int nodeSize;
    private static int frameSize;
    private static int run;
    private static int threads;
    private static long mismatches;
    private static CallThread* first;

    [ThreadStatic]
    private static CallThread* current;

    public static bool IsOn => (run & 1) == 1;

    public static long Mismatches => mismatches;

    public static int Threads => threads;

    public static void Prepare(Metric[] all)
    {
        int node = 0;
        int frame = 0;
        foreach(Metric metric in all)
        {
            metric.Place(node, frame);
            node += metric.NodeNumbers;
            frame += metric.FrameNumbers;
        }

        nodeSize = sizeof(CallNode) + (sizeof(long) * node);
        frameSize = sizeof(CallFrame) + (sizeof(long) * frame);
        metrics = all;
    }

    public static void Switch(bool isOn)
    {
        if(isOn != IsOn)
            run++;
    }

    [UnmanagedCallersOnly(EntryPoint = "EnterHook")]
    public static void Enter(MethodHandle* method)
    {
        CallThread* thread = Current();
        if(thread == null)
            return;
        CallNode* parent = thread->Depth > 0 ? Top(thread)->Node : thread->Root;
        CallNode* node = CallNode.Child(parent, method->Id, nodeSize);
        CallFrame* frame = thread->Push(frameSize);
        frame->Node = node;
        frame->Method = method;
        frame->Children = 0;
        foreach(Metric metric in metrics)
            metric.Enter(CallNode.Numbers(node) + metric.Node, CallFrame.Numbers(frame) + metric.Frame);
        frame->Start = Stopwatch.GetTimestamp();
    }

    [UnmanagedCallersOnly(EntryPoint = "LeaveHook")]
    public static void Leave(MethodHandle* method)
    {
        if(!IsOn)
            return;
        long now = Stopwatch.GetTimestamp();
        CallThread* thread = Current();
        if(thread == null || thread->Depth == 0)
            return;
        if(Top(thread)->Method == method || LeaveLostCalls(thread, method, now))
            Pop(thread, now);
    }

    public static void StartUnwind(nint function)
    {
        CallThread* thread = Current();
        if(thread != null)
            thread->StartUnwind(function);
    }

    public static void EndUnwind(bool isCaught)
    {
        CallThread* thread = Current();
        if(thread == null)
            return;
        nint function = thread->EndUnwind();
        if(!isCaught && function != 0 && thread->Depth > 0 && Top(thread)->Method->Function == function)
            Pop(thread, Stopwatch.GetTimestamp());
    }

    public static void Allocated(long bytes)
    {
        CallThread* thread = Current();
        if(thread == null || thread->Depth == 0)
            return;
        long* numbers = CallNode.Numbers(Top(thread)->Node);
        foreach(Metric metric in metrics)
            metric.Allocated(numbers + metric.Node, bytes);
    }

    public static CallNode* Merged()
    {
        CloseRunningCalls();
        CallNode* all = CallNode.Create(CallNode.Root, nodeSize);
        for(CallThread* thread = first; thread != null; thread = thread->Next)
            Merge(all, thread->Root);
        return all;
    }

    public static void Free(CallNode* node)
    {
        for(CallNode* child = node->FirstChild; child != null;)
        {
            CallNode* next = child->NextSibling;
            Free(child);
            child = next;
        }

        NativeMemory.Free(node);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CallThread* Current()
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

    private static CallThread* NewThread()
    {
        CallThread* thread = CallThread.Create(Interlocked.Increment(ref threads), nodeSize, frameSize);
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CallFrame* Top(CallThread* thread)
    {
        return thread->Frame(thread->Depth - 1, frameSize);
    }

    private static bool LeaveLostCalls(CallThread* thread, MethodHandle* method, long now)
    {
        Interlocked.Increment(ref mismatches);
        int index = thread->Depth - 1;
        while(index >= 0 && thread->Frame(index, frameSize)->Method != method)
            index--;
        if(index < 0)
            return false;
        while(thread->Depth > index + 1)
            Pop(thread, now);
        return true;
    }

    private static void Pop(CallThread* thread, long now)
    {
        CallFrame* frame = Top(thread);
        thread->Depth--;
        long total = now - frame->Start;
        if(thread->Depth > 0)
            Top(thread)->Children += total;
        Call call = default;
        call.Method = frame->Node->Method;
        call.Depth = thread->Depth;
        call.Thread = thread->Number;
        call.Start = frame->Start - begin;
        call.Total = total;
        call.Own = total - frame->Children;
        long* numbers = CallNode.Numbers(frame->Node);
        foreach(Metric metric in metrics)
            metric.Leave(call, numbers + metric.Node, CallFrame.Numbers(frame) + metric.Frame);
    }

    private static void CloseRunningCalls()
    {
        long now = Stopwatch.GetTimestamp();
        for(CallThread* thread = first; thread != null; thread = thread->Next)
        {
            while(thread->Run == run - 1 && thread->Depth > 0)
                Pop(thread, now);
        }
    }

    private static void Merge(CallNode* into, CallNode* from)
    {
        foreach(Metric metric in metrics)
            metric.Merge(CallNode.Numbers(into) + metric.Node, CallNode.Numbers(from) + metric.Node);
        for(CallNode* child = from->FirstChild; child != null; child = child->NextSibling)
            Merge(CallNode.Child(into, child->Method, nodeSize), child);
    }
}
