using ABox.Messages.Envelopes;
using Microsoft.Extensions.Logging;

namespace ABox.Messages.Bus.Scopes;

internal sealed class ScopeRouter(ILogger logger)
{
    private readonly object gate = new();
    private MessageBus[] joined = [];

    internal IDisposable Join(MessageBus bus)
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

    internal void Leave(MessageBus bus)
    {
        lock(gate)
        {
            joined = [.. joined.Where(b => b != bus)];
        }
    }

    internal void Route(ScopeRun run, MessageBus origin)
    {
        MessageBus[] targets;
        lock(gate)
        {
            targets = joined;
        }
        foreach(MessageBus target in targets.Where(t => t != origin && t.Group == origin.Group))
        {
            _ = RunInAsync(run, target);
        }
    }

    private async Task RunInAsync(ScopeRun run, MessageBus target)
    {
        string message = run.Message.GetType().Name;
        try
        {
            Envelope? envelope = await target.RunFromAsync(run).ConfigureAwait(false);
            if(envelope?.Exception is { } thrown)
            {
                logger.LogWarning(thrown, "The run of {Message} in another scope threw.", message);
            }
            else if(envelope?.Error is { } error)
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
