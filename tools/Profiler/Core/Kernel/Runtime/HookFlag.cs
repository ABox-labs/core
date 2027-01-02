using Silhouette;

namespace ABox.Profiler.Kernel.Runtime;

internal sealed class HookFlag(ICorProfilerInfo5 info, COR_PRF_MONITOR events)
{
    [ThreadStatic]
    private static int openOnThread;

    private readonly object access = new();
    private int open;

    public void Open()
    {
        lock(access)
        {
            openOnThread++;
            open++;
            if(open == 1)
                Set(events | COR_PRF_MONITOR.COR_PRF_MONITOR_ENTERLEAVE);
        }
    }

    public void Close()
    {
        if(openOnThread == 0)
            return;
        lock(access)
        {
            openOnThread--;
            open--;
            if(open == 0)
                Set(events);
        }
    }

    public void CloseAll()
    {
        while(openOnThread > 0)
            Close();
    }

    public HResult Set(COR_PRF_MONITOR flags)
    {
        return info.SetEventMask2(flags, COR_PRF_HIGH_MONITOR.COR_PRF_HIGH_MONITOR_EVENT_PIPE);
    }
}
