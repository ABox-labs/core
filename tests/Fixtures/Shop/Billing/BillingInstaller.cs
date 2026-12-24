using ABox.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Billing;

public sealed class BillingInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Services.AddKeyedSingleton("installer", nameof(BillingInstaller));
    }
}
