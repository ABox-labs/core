namespace ABox.Messages.Handlers;

internal sealed class PostedRun(Action cancel)
{
    private int claimed;

    internal bool Claim()
    {
        return Interlocked.Exchange(ref claimed, 1) == 0;
    }

    internal void Cancel()
    {
        if(Claim())
        {
            cancel();
        }
    }
}
