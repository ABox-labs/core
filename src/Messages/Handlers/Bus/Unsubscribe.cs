namespace ABox.Messages.Handlers;

internal sealed class Unsubscribe(Action remove): IDisposable
{
    private Action? remove = remove;

    public void Dispose()
    {
        Interlocked.Exchange(ref remove, null)?.Invoke();
    }
}
