using ABox.Messages.Contracts;
using ABox.Messages.Handlers;

namespace ABox.Serialization;

internal sealed class CommandConverter(Pipelines pipelines): Converter<ICommand>
{
    protected override IEnumerable<Type> Candidates(SerializerContext context)
    {
        return base.Candidates(context).Where(pipelines.Handles);
    }
}
