namespace ABox.Profiler.Metrics;

internal static class MetricList
{
    public static Metric[] Create(Settings settings)
    {
        return settings.Metrics.Select(name => Create(name, settings)).Prepend(new CallsAndTime()).ToArray();
    }

    private static Metric Create(string name, Settings settings)
    {
        return name switch
        {
            "outliers" => new Outliers(),
            "longest" => new Longest(),
            "allocations" => new Allocations(),
            "calls" => new EachCall($"{settings.Output}.calls"),
            _ => throw new ArgumentException($"No metric has the name '{name}'."),
        };
    }
}
