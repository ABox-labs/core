using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Tools;

public sealed class ToolsInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        services.AddKeyedSingleton("installer", nameof(ToolsInstaller));
    }
}
