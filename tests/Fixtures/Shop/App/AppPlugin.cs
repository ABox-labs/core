using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.App;

public sealed class AppPlugin: Installer
{
    protected override int Order => -1;

    protected override void Install(InstallContext context)
    {
        context.Services.AddKeyedSingleton("installer", nameof(AppPlugin));
    }
}
