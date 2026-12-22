namespace Messages.Tests.Scopes {
    using Messages.Tests.Scopes.Order.Bow;
    using Messages.Tests.Scopes.Order.Hum;
    using Messages.Tests.Scopes.Order.Lyre;
    using Microsoft.Extensions.DependencyInjection;
    using ABox.TypeScan;
    using ABox.Messages.Contracts;
    using ABox.Messages.Handlers;

    public sealed class ScopeOrderTests {
        [Test]
        public async Task T6_each_publish_hooks_of_one_priority_run_nearest_type_first_also_from_a_later_pipeline() {
            await using var bus = TestBus.Start(
                new LyreModule(),
                new PipelineBuilder<Lyre>().Where<IAfterCall, IWideMark>(),
                new PipelineBuilder<ILyre>());

            await bus.Publish(new Lyre());

            Assert.That(bus.Lines, Is.EqualTo(new[] { "a", "b", "near", "wide" }));
        }

        [Test]
        public async Task T7_typed_after_hooks_of_a_command_skip_the_reactions_and_get_the_responder_outcome_in_each_scope() {
            await using var bus = TestBus.Start(new HumModule(), new PipelineBuilder(typeof(ICommand<>)));

            var result = await bus.Publish(new Hum());

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(bus.Lines, Is.EqualTo(new[] {
                "fail", "responder", "typed:Success", "ok", "pipe:Success", "publish:Success" }));
        }

        [Test]
        public async Task T6_a_pipeline_run_alone_puts_an_each_publish_hook_of_a_higher_priority_before_an_each_pipeline_hook() {
            using var services = Services(new BowModule());

            await new PipelineBuilder<Bow>().Build(services).SendAsync(new Bow());

            Assert.That(services.GetRequiredService<Lines>().All, Is.EqualTo(new[] { "publish:5", "pipe:0", "ok" }));
        }

        static ServiceProvider Services(Module module) =>
            new ServiceCollection()
                .AddTypeScan(Module.ScopeOf(module))
                .AddSingleton<Lines>()
                .BuildServiceProvider();
    }
}
