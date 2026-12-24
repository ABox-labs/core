using ABox.Composition.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Installers;

public sealed class InstallContext: Registrations
{
    private readonly InstallPlan plan;
    private readonly HashSet<Type> installed = [];

    internal InstallContext(IServiceCollection services, InstallPlan plan): base(services)
    {
        this.plan = plan;
    }

    public void Install<TInstaller>() where TInstaller : Installer, new()
    {
        if(plan.Excludes(typeof(TInstaller)))
        {
            return;
        }
        if(!plan.Assemblies.Contains(typeof(TInstaller).Assembly))
        {
            throw new InvalidOperationException(
                $"The type scan does not read the assembly of {typeof(TInstaller).FullName}. "
                + $"Call Install<{typeof(TInstaller).Name}>() or Detect() on the CompositionRoot.");
        }
        Install(new TInstaller());
    }

    internal void Install(Installer installer)
    {
        if(installed.Add(installer.GetType()))
        {
            installer.Install(this);
        }
    }
}
