using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.App;

public sealed class AppInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        services.AddKeyedSingleton("installer", nameof(AppInstaller));
    }
}
