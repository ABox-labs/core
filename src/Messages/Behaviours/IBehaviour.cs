namespace ABox.Messages.Behaviours;

public interface IBehaviour
{
    TriggerScope? Scope { get; }

    int Priority { get; }
}
