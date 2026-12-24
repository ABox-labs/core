using ABox.Messages.Envelopes;

namespace ABox.Messages.Behaviours.Hooks;

public interface IAfterHook: IBehaviour
{
    Task CallAsync(Envelope envelope);
}
