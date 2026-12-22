namespace ABox.Serialization;

using ABox.Messages.Contracts;
using ABox.Messages.Handlers;

sealed class CommandConverter(Pipelines pipelines) : Converter<ICommand> {
    protected override IEnumerable<Type> Candidates(SerializerContext context) =>
        base.Candidates(context).Where(pipelines.Handles);
}
