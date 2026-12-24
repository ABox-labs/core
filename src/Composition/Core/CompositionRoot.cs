using System.Reflection;
using ABox.Composition.Containers;
using ABox.Composition.Installers;
using ABox.Composition.Installers.Detection;
using ABox.Composition.Scopes;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition;

public sealed class CompositionRoot
{
    private readonly HashSet<Assembly> apps = [];
    private readonly HashSet<Type> selected = [];
    private readonly HashSet<Type> excluded = [];
    private readonly List<Action<InstallContext>> steps = [];
    private ContainerBridge? bridge;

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

    public CompositionRoot Configure(Action<InstallContext> configure)
    {
        steps.Add(configure ?? throw new ArgumentNullException(nameof(configure)));
        return this;
    }

    public CompositionRoot UseContainer(ContainerBridge container)
    {
        bridge = container ?? throw new ArgumentNullException(nameof(container));
        return this;
    }

    public OwnedScope Build()
    {
        ContainerBridge container = bridge
            ?? throw new InvalidOperationException("The root has no container. Select one with UseContainer, for example new MicrosoftBridge().");
        ServiceCollection services = new ServiceCollection();
        InstallContext context = InstallInto(services);
        services.AddTransient(provider => new Scope(container, provider));
        return new OwnedScope(container, container.Build(services, context.ContainerRules));
    }

    public void InstallTo(IServiceCollection services)
    {
        InstallContext context = InstallInto(services ?? throw new ArgumentNullException(nameof(services)));
        if(context.ContainerRules.Count > 0)
        {
            throw new InvalidOperationException(
                $"An installer configures the container builder {context.ContainerRules[0].Builder.FullName}, "
                + "but InstallTo has no container. Use UseContainer and Build.");
        }
    }

    private InstallContext InstallInto(IServiceCollection services)
    {
        InstallPlan plan = new InstallPlan(apps, selected, [.. excluded]);
        InstallContext context = new InstallContext(services, plan);
        services.AddTypeScan(plan.Scope());
        foreach(Installer installer in plan.Installers)
        {
            context.Install(installer);
        }
        foreach(Action<InstallContext> step in steps)
        {
            step(context);
        }
        return context;
    }
}
