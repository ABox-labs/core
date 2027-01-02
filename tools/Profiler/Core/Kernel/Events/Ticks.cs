using System.Diagnostics;

namespace ABox.Profiler.Kernel.Events;

internal static class Ticks
{
    public static double ToMilliseconds(long ticks)
    {
        return ticks * 1000.0 / Stopwatch.Frequency;
    }

    public static long FromMicroseconds(long microseconds)
    {
        return microseconds * Stopwatch.Frequency / 1_000_000;
    }
}
