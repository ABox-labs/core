namespace ABox.Composition;

public abstract class Installer
{
    protected internal virtual int Order => 0;

    protected internal abstract void Install(InstallContext context);
}
