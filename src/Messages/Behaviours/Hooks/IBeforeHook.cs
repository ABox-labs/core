using ABox.Messages.Envelopes;

namespace ABox.Messages.Behaviours.Hooks;

public interface IBeforeHook: IBehaviour
{
    Task<object> CallAsync(Envelope envelope);
}
