using ABox.Profiler.Calls;
using ABox.Profiler.Hooks;
using ABox.Profiler.Methods;

namespace ABox.Profiler.Control;

internal sealed class Measurement(Stubs stubs, MethodCatalog methods, Recompiler recompiler, CallTreeFile file)
{
    private static readonly TimeSpan timeForRunningHooks = TimeSpan.FromMilliseconds(100);

    public void Start()
    {
        CallTree.Switch(true);
        stubs.Activate(true);
    }

    public void Resume(string[] details)
    {
        MethodChange change = methods.Detail(details);
        if(CallTree.IsOn)
        {
            recompiler.Change(change);
            return;
        }

        Start();
        recompiler.AddHooks(methods.Measured());
    }

    public void Pause(string path)
    {
        Stop(path);
        recompiler.RemoveHooks(methods.Measured());
    }

    public void Stop(string path)
    {
        if(!CallTree.IsOn)
            return;
        CallTree.Switch(false);
        stubs.Activate(false);
        Thread.Sleep(timeForRunningHooks);
        file.Write(path);
    }
}
