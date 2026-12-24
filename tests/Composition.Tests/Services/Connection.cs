namespace Composition.Tests.Services;

public sealed class Connection: IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
    }
}
