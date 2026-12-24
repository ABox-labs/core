using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.App;

public sealed class AppInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Services.AddKeyedSingleton("installer", nameof(AppInstaller));
    }
}
