using ABox.Profiler.Kernel.Listeners;
using ABox.Profiler.Kernel.Metrics;

namespace ABox.Profiler.Kernel.Events;

internal sealed unsafe class Feed<TEvent>(Listener[] listeners, Metric[] metrics)
{
    private readonly Listener<TEvent>[] listeners = listeners.OfType<Listener<TEvent>>().ToArray();
    private readonly Metric<TEvent>[] metrics = metrics.OfType<Metric<TEvent>>().ToArray();

    public bool IsUsed => metrics.Length > 0;

    public void Record(in TEvent found, byte* values)
    {
        if(!Accepts(found))
            return;
        foreach(Metric<TEvent> metric in metrics)
            metric.Record(found, values);
    }

    public bool Accepts(in TEvent found)
    {
        foreach(Listener<TEvent> listener in listeners)
        {
            if(listener.Accepts(found))
                return true;
        }

        return listeners.Length == 0;
    }
}
