using System.Diagnostics;

namespace KnownWork;

public sealed class Times
{
    public void Run()
    {
        Spin(50);
        Private();
        Other();
    }

    public void Other()
    {
        Spin(30);
    }

    public async Task RunAsync()
    {
        Spin(20);
        await Task.Delay(20);
        Spin(40);
    }

    internal static void Spin(int milliseconds)
    {
        long start = Stopwatch.GetTimestamp();
        while(Stopwatch.GetElapsedTime(start).TotalMilliseconds < milliseconds)
            Thread.SpinWait(10);
    }

    private static void Private()
    {
        Spin(20);
    }
}
