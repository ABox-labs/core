namespace ABox.Messages.Pipelines;

internal sealed class PipelineDefaults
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
