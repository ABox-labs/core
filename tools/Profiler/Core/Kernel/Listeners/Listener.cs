namespace ABox.Profiler.Kernel.Listeners;

internal abstract class Listener;

internal abstract class Listener<TEvent>: Listener
{
    public abstract bool Accepts(in TEvent found);
}
