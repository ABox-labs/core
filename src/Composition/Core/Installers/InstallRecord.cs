using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Installers;

internal sealed class InstallRecord(InstallPlan? plan = null)
{
    private readonly HashSet<Type> installed = [];

    internal static InstallRecord Of(IServiceCollection services)
    {
        if(services.Where(d => !d.IsKeyedService).Select(d => d.ImplementationInstance).OfType<InstallRecord>().LastOrDefault() is { } found)
        {
            return found;
        }
        InstallRecord record = new InstallRecord();
        services.AddSingleton(record);
        return record;
    }

    internal void Install(Installer installer, IServiceCollection services)
    {
        Type type = installer.GetType();
        if(plan?.Excludes(type) == true)
        {
            return;
        }
        if(plan?.Assemblies.Contains(type.Assembly) == false)
        {
            throw new InvalidOperationException(
                $"The type scan does not read the assembly of {type.FullName}. "
                + $"Call Install<{type.Name}>() or Detect() on the CompositionRoot.");
        }
        if(installed.Add(type))
        {
            installer.Install(services);
        }
    }
}
