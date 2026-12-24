using ABox.Composition.Installers;
using ABox.Messages;
using ABox.TypeScan.Types;

namespace ABox.Serialization;

public sealed class SerializationInstaller: Installer
{
    protected override void Install(InstallContext context)
    {
        context.Services.AddBus().AddSerializer(TypesOf.In(context.Services)!);
    }
}
