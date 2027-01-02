using ABox.Profiler.Kernel.Calls;
using ABox.Profiler.Kernel.Runtime;
using ABox.Profiler.Kernel.Methods;
using ABox.Profiler.Kernel.Reporters;

namespace ABox.Profiler.Kernel.Control;

internal sealed class Measurement(Settings settings, CallRecorder recorder, Stubs stubs, MethodCatalog methods, Recompiler recompiler, Report report)
{
    private static readonly TimeSpan timeForRunningHooks = TimeSpan.FromMilliseconds(100);

    public void Start()
    {
        recorder.Switch(true);
        stubs.Activate(true);
    }

    public void Resume(string[] names)
    {
        settings.Names = names;
        MethodChange change = methods.ChooseAgain();
        if(recorder.IsOn)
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
        if(!recorder.IsOn)
            return;
        recorder.Switch(false);
        stubs.Activate(false);
        Thread.Sleep(timeForRunningHooks);
        report.Write(path);
    }
}
