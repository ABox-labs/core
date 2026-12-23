namespace ABox.Messages.Handlers;

internal sealed class BusSettings
{
    internal ThrowStop ThrowStop { get; set; } = ThrowStop.Handler;

    internal PipelineDefinition? DefaultPipeline { get; set; }

    internal bool WithoutDefaultPipeline { get; set; }

    internal PipelineDefinition Fallback()
    {
        return WithoutDefaultPipeline ? PipelineDefinition.Default() with { Removed = true }
            : DefaultPipeline ?? PipelineDefinition.Default();
    }
}
