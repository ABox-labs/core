using ABox.Messages.Contracts;
using Microsoft.Extensions.Logging;

namespace ABox.Messages.Handlers;

internal sealed class ScopeRouter(ILogger logger)
{
    private readonly object gate = new();
    private Bus[] joined = [];

    internal IDisposable Join(Bus bus)
    {
        lock(gate)
        {
            if(!joined.Contains(bus))
            {
                joined = [.. joined, bus];
            }
        }
        return new Unsubscribe(() => Leave(bus));
    }

    internal void Leave(Bus bus)
    {
        lock(gate)
        {
            joined = [.. joined.Where(b => b != bus)];
        }
    }

    internal void Route(ScopeRun run, Bus origin)
    {
        Bus[] targets;
        lock(gate)
        {
            targets = joined;
        }
        foreach(Bus? target in targets.Where(t => t != origin))
        {
            _ = RunInAsync(run, target);
        }
    }

    private async Task RunInAsync(ScopeRun run, Bus target)
    {
        string message = run.Message.GetType().Name;
        try
        {
            Envelope envelope = await run.RunInAsync(target).ConfigureAwait(false);
            if(envelope.Exception is { } thrown)
            {
                logger.LogWarning(thrown, "The run of {Message} in another scope threw.", message);
            }
            else if(envelope.Error is { } error)
            {
                logger.LogWarning(
                    "The run of {Message} in another scope gave {Code}: {Text}", message, error.Code, error.Message);
            }
        }
        catch(ObjectDisposedException e)
        {
            logger.LogDebug(e, "The scope of the run of {Message} ended.", message);
        }
        catch(Exception e)
        {
            logger.LogWarning(e, "The run of {Message} in another scope threw.", message);
        }
    }
}
