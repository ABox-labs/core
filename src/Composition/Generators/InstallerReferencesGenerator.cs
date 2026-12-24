using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ABox.Composition.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class InstallerReferencesGenerator: IIncrementalGenerator
{
    private const string Library = "ABox.Composition";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValueProvider<string?> source = context.CompilationProvider.Select((compilation, _) => SourceOf(compilation));
        context.RegisterSourceOutput(source, (output, text) =>
        {
            if(text is not null)
            {
                output.AddSource("InstallerReferences.g.cs", text);
            }
        });
    }

    private static string? SourceOf(Compilation compilation)
    {
        IReadOnlyList<IAssemblySymbol> references = [.. compilation.SourceModule.ReferencedAssemblySymbols];
        return references.Any(reference => reference.Name == Library)
            ? $"[assembly: ABox.Composition.Installers.Detection.InstallerReferences({string.Join(", ", references.Where(UsesLibrary).Select(LiteralOf))})]\n"
            : null;
    }

    private static bool UsesLibrary(IAssemblySymbol assembly)
    {
        return assembly.Modules.Any(module => module.ReferencedAssemblies.Any(reference => reference.Name == Library));
    }

    private static string LiteralOf(IAssemblySymbol assembly)
    {
        return SymbolDisplay.FormatLiteral(assembly.Name, quote: true);
    }
}
