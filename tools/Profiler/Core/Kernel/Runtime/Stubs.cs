using System.Runtime.InteropServices;

namespace ABox.Profiler.Kernel.Runtime;

internal sealed unsafe class Stubs
{
    private readonly int* active;

    public Stubs()
    {
        nint enter;
        nint leave;
        int* active;
        GetStubs(&enter, &leave, &active);
        Enter = enter;
        Leave = leave;
        this.active = active;
    }

    public nint Enter { get; }

    public nint Leave { get; }

    public void Activate(bool isActive)
    {
        Volatile.Write(ref *active, isActive ? 1 : 0);
    }

    [DllImport("__Internal")]
    private static extern void GetStubs(nint* enter, nint* leave, int** active);
}
