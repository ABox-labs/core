using System.ComponentModel;

namespace ABox.Composition.Installers.Detection;

[AttributeUsage(AttributeTargets.Assembly)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class InstallerReferencesAttribute(params string[] assemblies): Attribute
{
    public IReadOnlyList<string> Assemblies { get; } = assemblies;
}
