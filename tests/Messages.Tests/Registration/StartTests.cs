using ABox.Messages;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Bus.Diagnostics;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines;
using Messages.Tests.Registration.Lonely;
using Microsoft.Extensions.DependencyInjection;

namespace Messages.Tests.Registration
{
    public sealed class StartTests
    {
        [Test]
        public void A_message_with_no_handler_stops_the_start_when_its_check_level_is_error()
        {
            InvalidOperationException? error = Assert.Throws<InvalidOperationException>(() => TestBus.Start(
                [new LonelyModule()], services => services.AddSingleton(new DiagnosticSettings { NoHandler = DiagnosticLevel.Error })));

            Assert.That(error!.Message, Does.StartWith("Messages.Tests.Registration.Lonely.LonelyQuestion has no handler"));
        }

        [Test]
        public void A_filter_of_a_type_that_is_not_a_kind_fails()
        {
            ArgumentException? error = Assert.Throws<ArgumentException>(() => new PipelineBuilder<LonelyQuestion>().Where<string>(typeof(object)));

            Assert.That(error!.Message, Does.StartWith("System.String is not a kind of a pipeline filter."));
        }

        [Test]
        public void G2_a_filter_type_that_is_not_of_the_filter_kind_fails()
        {
            ArgumentException? error = Assert.Throws<ArgumentException>(
                () => new PipelineBuilder<LonelyQuestion>().Where<IValidator>(typeof(string)));

            Assert.That(error!.Message, Is.EqualTo(
                "System.String is not a filter type of the kind IValidator. "
                + "Use a type that implements IValidator, a marker interface, a base class, "
                + "or an open generic base of IValidator with the message as its first type parameter, "
                + "and no other type parameter. (Parameter 'type')"));
        }

        [Test]
        public void A_pipeline_of_a_type_that_is_not_a_message_fails()
        {
            ArgumentException? error = Assert.Throws<ArgumentException>(
                () => new ServiceCollection().AddPipeline(new PipelineBuilder<string>()));

            Assert.That(error!.Message, Does.StartWith("System.String is not a message, so it has no pipeline on the bus."));
        }
    }
}

namespace Messages.Tests.Registration.Lonely
{
    public sealed class LonelyModule: Module;

    public sealed record LonelyQuestion: Message<int>;
}
