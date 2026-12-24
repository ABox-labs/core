using ABox.Messages.Catalog;
using ABox.Messages.Messages;

namespace ABox.Serialization.Converters;

internal sealed class MessageConverter(MessageCatalog catalog): Converter<IMessage>
{
    private readonly Dictionary<Type, MessageEntry> handled = catalog.All.Where(entry => entry.HasHandler).ToDictionary(entry => entry.Message);

    protected override IEnumerable<Type> Candidates(SerializerContext context)
    {
        return handled.Keys.Where(context.Base.IsAssignableFrom);
    }

    protected override IEnumerable<string> KeysOf(Type type, SerializerContext context)
    {
        string key = handled[type].Key;
        return [key, MessageKeys.NameOf(key)];
    }
}
