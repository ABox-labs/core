using ABox.Composition;
using ABox.Composition.Installers;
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
    public void A_selected_installer_installs_after_the_installers_of_its_references()
    {
        Assert.That(InstalledBy(new CompositionRoot().Install<BillingInstaller>()),
            Is.EqualTo(new[] { "OrdersInstaller", "BillingInstaller" }));
    }

    [Test]
    public void Without_leaves_out_a_reference_of_a_selected_installer()
    {
        Assert.That(InstalledBy(new CompositionRoot().Install<BillingInstaller>().Without<OrdersInstaller>()),
            Is.EqualTo(new[] { "BillingInstaller" }));
    }

    [Test]
    public void A_service_collection_with_no_root_installs_each_installer_one_time()
    {
        IServiceCollection services = new ServiceCollection().Install<OrdersInstaller>().Install<OrdersInstaller>();

        Assert.That(services.Count(service => service.IsKeyedService), Is.EqualTo(1));
    }

    [Test]
    public void A_service_collection_with_no_root_installs_the_references_first()
    {
        Assert.That(InstalledIn(new ServiceCollection().Install<BillingInstaller>()),
            Is.EqualTo(new[] { "OrdersInstaller", "BillingInstaller" }));
    }

    [Test]
    public void Without_also_leaves_out_a_reference_of_an_installer_in_Configure()
    {
        CompositionRoot root = new CompositionRoot()
            .Without<OrdersInstaller>()
            .Configure(services => services.Install<BillingInstaller>());

        Assert.That(InstalledBy(root), Is.EqualTo(new[] { "BillingInstaller" }));
    }

    private static IEnumerable<string> InstalledBy(CompositionRoot root)
    {
        ServiceCollection services = new();
        root.InstallTo(services);
        return InstalledIn(services);
    }

    private static IEnumerable<string> InstalledIn(IServiceCollection services)
    {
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
