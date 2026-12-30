using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests;

public abstract class Module
{
    public virtual Type Root => GetType();

    public virtual IEnumerable<Type> CloseArguments => [];

    public virtual void Configure(IServiceCollection services)
    {
    }

    public static TypeScope ScopeOf(params IReadOnlyList<Module> modules)
    {
        return new(
            modules.Select(m => m.Root.Assembly),
            modules.Select(m => m.Root.Namespace).OfType<string>(),
            modules.SelectMany(m => m.CloseArguments));
    }
}

public sealed class OpenProbesModule: Module
{
    public override Type Root => typeof(OpenProbes.Inspected);

    public override IEnumerable<Type> CloseArguments => [typeof(OpenProbes.Inspected)];
}

public sealed class OpenMetersModule: Module
{
    public override Type Root => typeof(OpenMeters.IAmount);

    public override void Configure(IServiceCollection services)
    {
        services.AddSingleton<OpenMeters.MeterLog>();
        services.AddScoped(typeof(OpenMeters.Tally<>));
    }
}

public sealed class MessageHooksModule: Module
{
    public override Type Root => typeof(MessageHooks.RecordEachMessage);
}

public sealed class KeyRulesModule: Module
{
    public override Type Root => typeof(KeyRules.FeatureKeysAttribute);
}
