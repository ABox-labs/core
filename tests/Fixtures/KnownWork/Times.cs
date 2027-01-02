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

    public void RunWithOutlier()
    {
        for(int i = 0; i < 100; i++)
            Sometimes(i == 50);
    }

    public void Sometimes(bool isSlow)
    {
        Spin(isSlow ? 30 : 0);
    }

    public async Task WaitTwice()
    {
        await Task.Delay(100);
        await Task.Delay(100);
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
