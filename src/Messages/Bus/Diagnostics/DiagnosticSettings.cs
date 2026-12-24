namespace ABox.Messages.Bus.Diagnostics;

public sealed record DiagnosticSettings
{
    public DiagnosticLevel NoHandler { get; init; } = DiagnosticLevel.Warning;
    public DiagnosticLevel OnlyDefault { get; init; } = DiagnosticLevel.Info;
}
