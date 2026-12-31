using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Installers;

internal sealed class InstallRecord
{
    private readonly HashSet<Type> installed = [];

    internal static InstallRecord Of(IServiceCollection services)
    {
        if(services.Where(d => !d.IsKeyedService).Select(d => d.ImplementationInstance).OfType<InstallRecord>().LastOrDefault() is { } found)
        {
            return found;
        }
        InstallRecord record = new InstallRecord();
        services.AddSingleton(record);
        return record;
    }

    internal void Exclude(IEnumerable<Type> installers)
    {
        installed.UnionWith(installers);
    }

    internal void Install(InstallPlan plan, IServiceCollection services)
    {
        foreach(Installer installer in plan.Installers)
        {
            if(installed.Add(installer.GetType()))
            {
                installer.Install(services);
            }
        }
    }
}
