namespace Composition.Tests.Services;

public sealed class Session: IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
    }
}
