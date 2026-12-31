using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Pipelines;

internal sealed class PipelineDefaults
{
    internal ThrowStop ThrowStop { get; set; } = ThrowStop.Handler;

    internal PipelineDefinition? DefaultPipeline { get; set; }

    internal bool WithoutDefaultPipeline { get; set; }

    internal static PipelineDefaults Of(IServiceCollection services)
    {
        if(services.Where(d => !d.IsKeyedService).Select(d => d.ImplementationInstance).OfType<PipelineDefaults>().FirstOrDefault() is { } found)
        {
            return found;
        }
        PipelineDefaults defaults = new PipelineDefaults();
        services.AddSingleton(defaults);
        return defaults;
    }

    internal PipelineDefinition Fallback()
    {
        return WithoutDefaultPipeline ? PipelineDefinition.Default() with { Removed = true }
            : DefaultPipeline ?? PipelineDefinition.Default();
    }
}
