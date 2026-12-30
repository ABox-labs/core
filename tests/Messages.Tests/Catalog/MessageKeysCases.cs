using ABox.Messages.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Catalog.Keys
{
    public sealed class KeysModule: Module
    {
        public override void Configure(IServiceCollection services)
        {
            services.AddSingleton<MessageKeys, FeatureKeys>();
        }
    }

    public sealed class FeatureKeys: MessageKeys
    {
        protected override string KeyOf(Type message)
        {
            return message.Namespace?.Split('.') is [.., "Features", var feature, "Slices", _]
                ? $"{KebabCase.Of(feature)}/{NameOf(message)}"
                : base.KeyOf(message);
        }
    }

    public sealed record StartedMessage: Message;
}

namespace Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Create
{
    public sealed record CreateCommand: Command<int>;

    public sealed record CreatedMessage: Message;
}

namespace Messages.Tests.Catalog.Keys.Features.Notebook.Slices.Count
{
    public sealed record CountMessage: Message<int>;
}

namespace Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Create
{
    public sealed record CreateCommand: Command<int>;
}

namespace Messages.Tests.Catalog.Keys.Features.Tasks.Slices.Remove
{
    public sealed record RemoveCommand: Command<int>
    {
        public override string Key => "tasks/delete";
    }
}

namespace Messages.Tests.Catalog.StoredNullKey
{
    public sealed class StoredNullKeyModule: Module;

    public sealed record Titled(string Text): Message
    {
        public override string Key => Text;
    }
}
