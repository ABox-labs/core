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

    internal void Install(Installer installer, IServiceCollection services)
    {
        if(installed.Add(installer.GetType()))
        {
            installer.Install(services);
        }
    }
}
