using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.Messages.Handlers;
using ABox.Messages.Handlers.Lookup;

namespace ABox.Messages.Pipelines.Stages;

internal sealed record PlacedHandler(HandlerMatch Match, IHandler? Instance, Exception? Failure): IBehaviour
{
    public TriggerScope? Scope => Instance?.Scope;

    public int Priority => Instance?.Priority ?? 0;

    internal static PlacedHandler Of(HandlerMatch match, Envelope envelope)
    {
        try
        {
            return new(match, StageBehaviours.Resolve<IHandler>(match.Handler, envelope), null);
        }
        catch(Exception e)
        {
            return new(match, null, e);
        }
    }

    internal IHandler Resolved => Failure is null ? Instance! : throw Failure;
}
