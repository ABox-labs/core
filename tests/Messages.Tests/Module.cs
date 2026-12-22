namespace Messages.Tests;

using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;

// One part of a test app: the types of a namespace, and its services.
public abstract class Module {
    // A type of the namespace. The default is the module itself.
    public virtual Type Root => GetType();

    public virtual IEnumerable<Type> CloseArguments => [];

    public virtual void Configure(IServiceCollection services) {
    }

    public static TypeScope ScopeOf(params IReadOnlyList<Module> modules) => new(
        modules.Select(m => m.Root.Assembly),
        modules.Select(m => m.Root.Namespace).OfType<string>(),
        modules.SelectMany(m => m.CloseArguments));
}

public sealed class OpenProbesModule : Module {
    public override Type Root => typeof(OpenProbes.Inspected);

    public override IEnumerable<Type> CloseArguments => [typeof(OpenProbes.Inspected)];
}

public sealed class MessageHooksModule : Module {
    public override Type Root => typeof(MessageHooks.RecordEachMessage);
}
