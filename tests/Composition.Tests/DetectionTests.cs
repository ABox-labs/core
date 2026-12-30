using ABox.Composition;
using ABox.Composition.Installers;
using ABox.Composition.Microsoft;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;
using Shop.App;
using Shop.Billing;
using Shop.Orders;

namespace Composition.Tests;

public sealed class DetectionTests
{
    [Test]
    public void Detect_installs_a_library_before_its_user_and_the_app_last()
    {
        Assert.That(InstalledBy(new CompositionRoot().Detect(typeof(AppInstaller).Assembly)),
            Is.EqualTo(new[] { "OrdersInstaller", "BillingInstaller", "AppPlugin", "AppInstaller" }));
    }

    [Test]
    public void Without_leaves_out_a_detected_installer()
    {
        CompositionRoot root = new CompositionRoot().Detect(typeof(AppInstaller).Assembly).Without<BillingInstaller>();

        Assert.That(InstalledBy(root), Is.EqualTo(new[] { "OrdersInstaller", "AppPlugin", "AppInstaller" }));
        Assert.That(ScannedBy(root), Does.Not.Contain("Shop.Billing").And.Contain("Shop.Orders"));
    }

    [Test]
    public void The_type_scan_reads_the_app_and_each_library_with_an_installer()
    {
        Assert.That(ScannedBy(new CompositionRoot().Detect(typeof(AppInstaller).Assembly)),
            Is.EqualTo(new[] { "Shop.Orders", "Shop.Billing", "Shop.App" }));
    }

    [Test]
    public void A_detected_and_selected_installer_installs_one_time()
    {
        CompositionRoot root = new CompositionRoot()
            .Detect(typeof(OrdersInstaller).Assembly)
            .Install<OrdersInstaller>()
            .Configure(services => services.Install<OrdersInstaller>());

        Assert.That(InstalledBy(root), Is.EqualTo(new[] { "OrdersInstaller" }));
    }

    [Test]
    public void An_app_with_no_generated_list_gives_a_clear_error()
    {
        Assert.That(() => new CompositionRoot().Detect(typeof(DetectionTests).Assembly),
            Throws.InvalidOperationException.With.Message.StartsWith("The build of Composition.Tests wrote no list of installers."));
    }

    [Test]
    public void An_installer_from_an_assembly_with_no_scan_gives_a_clear_error()
    {
        CompositionRoot root = new CompositionRoot().Configure(services => services.Install<OrdersInstaller>());

        Assert.That(() => root.Build(new MicrosoftBridge()), Throws.InvalidOperationException.With.Message.StartsWith("The type scan does not read the assembly of Shop.Orders.OrdersInstaller."));
    }

    [Test]
    public void A_service_collection_with_no_root_installs_each_installer_one_time()
    {
        IServiceCollection services = new ServiceCollection().Install<OrdersInstaller>().Install<OrdersInstaller>();

        Assert.That(services.Count(service => service.IsKeyedService), Is.EqualTo(1));
    }

    private static IEnumerable<string> InstalledBy(CompositionRoot root)
    {
        ServiceCollection services = new();
        root.InstallTo(services);
        return services.Where(service => service.IsKeyedService).Select(service => (string)service.KeyedImplementationInstance!);
    }

    private static IEnumerable<string?> ScannedBy(CompositionRoot root)
    {
        ServiceCollection services = new();
        root.InstallTo(services);
        return services.Select(service => service.IsKeyedService ? null : service.ImplementationInstance)
            .OfType<TypesOf>().Single().Scope.Assemblies.Select(assembly => assembly.GetName().Name);
    }
}
