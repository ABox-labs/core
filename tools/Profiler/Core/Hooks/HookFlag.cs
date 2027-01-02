using Silhouette;

namespace ABox.Profiler.Hooks;

internal sealed class HookFlag(ICorProfilerInfo3 info, COR_PRF_MONITOR events)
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
                info.SetEventMask(events | COR_PRF_MONITOR.COR_PRF_MONITOR_ENTERLEAVE);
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
                info.SetEventMask(events);
        }
    }

    public void CloseAll()
    {
        while(openOnThread > 0)
            Close();
    }
}
