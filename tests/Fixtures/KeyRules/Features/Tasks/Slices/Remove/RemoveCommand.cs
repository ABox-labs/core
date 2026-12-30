using ABox.Messages.Messages;

namespace KeyRules.Features.Tasks.Slices.Remove;

public sealed record RemoveCommand: Command<int>
{
    public override string Key => "tasks/delete";
}
