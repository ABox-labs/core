using ABox.Composition.Installers;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Orders;

public sealed class OrdersInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Services.AddKeyedSingleton("installer", nameof(OrdersInstaller));
    }
}
