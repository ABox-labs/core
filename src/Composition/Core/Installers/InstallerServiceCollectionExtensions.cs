using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Installers;

public static class InstallerServiceCollectionExtensions
{
    public static IServiceCollection Install<TInstaller>(this IServiceCollection services) where TInstaller : Installer, new()
    {
        InstallRecord.Of(services).Install(new InstallPlan([], [typeof(TInstaller)], []), services);
        return services;
    }
}
