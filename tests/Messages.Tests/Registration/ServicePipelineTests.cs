using ABox.Messages;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Registration.ServicePipeline;

public sealed class ServicePipelineTests
{
    [Test]
    public async Task A_pipeline_class_in_the_services_runs_its_handlers_and_uses_a_service()
    {
        await using TestBus bus = Start(services => services
            .AddSingleton(new RunnerChoice(true))
            .AddScoped<PipelineBuilder, ParcelPipeline>());

        await bus.Send(new Parcel());

        Assert.That(bus.Lines, Is.EqualTo(new[] { "ParcelRunner", "ParcelReaction" }));
    }

    [Test]
    public void HasPipeline_finds_a_builder_object_in_the_services()
    {
        IServiceCollection services = new ServiceCollection().AddSingleton<PipelineBuilder>(new PipelineBuilder<Parcel>());

        Assert.That(services.HasPipeline(typeof(Parcel)), Is.True);
    }

    [Test]
    public async Task A_pipeline_in_the_services_with_the_target_of_another_pipeline_fails()
    {
        await using TestBus bus = Start(services => services
            .AddPipeline(new PipelineBuilder<Parcel>())
            .AddScoped<PipelineBuilder>(_ => new PipelineBuilder<Parcel>()));

        Assert.That(() => bus.Bus, Throws.InvalidOperationException.With.Message.StartsWith(
            $"Two pipelines are registered for {typeof(Parcel).FullName} with the same filters"));
    }

    [Test]
    public async Task A_pipeline_in_the_services_of_a_type_that_is_not_a_message_fails()
    {
        await using TestBus bus = Start(services => services.AddScoped<PipelineBuilder>(_ => new PipelineBuilder<string>()));

        Assert.That(() => bus.Bus, Throws.ArgumentException.With.Message.StartsWith(
            "System.String is not a message, so it has no pipeline on the bus."));
    }

    private static TestBus Start(Action<IServiceCollection> configure)
    {
        return TestBus.Start([new ServicePipelineModule()], configure);
    }
}

public sealed class ServicePipelineModule: Module;

public sealed record RunnerChoice(bool UseRunner);

public sealed class ParcelPipeline: PipelineBuilder
{
    public ParcelPipeline(RunnerChoice choice): base(typeof(Parcel))
    {
        if(choice.UseRunner)
        {
            Runner<ParcelRunner>();
        }
    }
}

public sealed class ParcelRunner(Lines lines): IRunner
{
    public Task RunAsync(Envelope envelope, Func<Envelope, Task> run)
    {
        lines.Add(nameof(ParcelRunner));
        return run(envelope);
    }
}

public sealed record Parcel: Message;

public sealed class ParcelReaction(Lines lines): Reaction<Parcel>
{
    public override Task<Result> HandleAsync(IEnvelope<Parcel> envelope)
    {
        lines.Add(nameof(ParcelReaction));
        return Task.FromResult(Result.Success);
    }
}
