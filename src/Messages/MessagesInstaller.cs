using ABox.Composition.Installers;

namespace ABox.Messages;

public sealed class MessagesInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Services.AddBus();
    }
}
