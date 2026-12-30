using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Installers;

public abstract class Installer
{
    protected internal virtual int Order => 0;

    protected internal abstract void Install(IServiceCollection services);
}
