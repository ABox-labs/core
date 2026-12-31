using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Billing;

public sealed class BillingInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        services.AddKeyedSingleton("installer", nameof(BillingInstaller));
    }
}
