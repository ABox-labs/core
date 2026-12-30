using System.Reflection;
using ABox.Composition.Containers;
using ABox.Composition.Installers;
using ABox.Composition.Installers.Detection;
using ABox.Composition.Scopes;
using ABox.Types;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition;

public class CompositionRoot
{
    private readonly HashSet<Assembly> apps = [];
    private readonly HashSet<Type> selected = [];
    private readonly HashSet<Type> excluded = [];
    private readonly List<Action<IServiceCollection>> steps = [];

    public CompositionRoot Detect()
    {
        return Detect(Assembly.GetEntryAssembly()
            ?? throw new InvalidOperationException("This process has no entry assembly. Give the assembly of the app: Detect(typeof(App).Assembly)."));
    }

    public CompositionRoot Detect(Assembly app)
    {
        if(app is null)
        {
            throw new ArgumentNullException(nameof(app));
        }
        if(!app.IsDefined(typeof(InstallerReferencesAttribute)))
        {
            throw new InvalidOperationException(
                $"The build of {app.GetName().Name} wrote no list of installers. "
                + "Reference the package ABox.Composition in that project, so its generator runs.");
        }
        apps.Add(app);
        return this;
    }

    public CompositionRoot Install<TInstaller>() where TInstaller : Installer, new()
    {
        selected.Add(typeof(TInstaller));
        return this;
    }

    public CompositionRoot Without<TInstaller>() where TInstaller : Installer
    {
        excluded.Add(typeof(TInstaller));
        return this;
    }

    public CompositionRoot Configure(Action<IServiceCollection> configure)
    {
        steps.Add(configure ?? throw new ArgumentNullException(nameof(configure)));
        return this;
    }

    public OwnedScope Build(ContainerBridge bridge)
    {
        if(bridge is null)
        {
            throw new ArgumentNullException(nameof(bridge));
        }
        ServiceCollection services = new ServiceCollection();
        InstallTo(services);
        services.AddTransient(provider => new Scope(bridge, provider));
        IServiceProvider provider = bridge.Build(services);
        return new OwnedScope(bridge, provider, provider);
    }

    public void InstallTo(IServiceCollection services)
    {
        if(services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }
        InstallPlan plan = new InstallPlan(apps, selected, [.. excluded]);
        InstallRecord record = new InstallRecord(plan);
        services.AddSingleton(record);
        services.AddTypeScan(plan.Scope());
        foreach(Installer installer in plan.Installers)
        {
            record.Install(installer, services);
        }
        foreach(Action<IServiceCollection> step in steps)
        {
            step(services);
        }
    }
}
