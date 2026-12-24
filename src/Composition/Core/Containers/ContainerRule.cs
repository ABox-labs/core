namespace ABox.Composition.Containers;

internal sealed record ContainerRule(Type Builder, Action<object> Configure)
{
    internal static ContainerRule Of<TBuilder>(Action<TBuilder> configure) where TBuilder : class
    {
        return new ContainerRule(typeof(TBuilder), builder => configure((TBuilder)builder));
    }

    internal void Apply(object builder)
    {
        if(!Builder.IsInstanceOfType(builder))
        {
            throw new InvalidOperationException(
                $"An installer configures the container builder {Builder.FullName}, but the app uses {builder.GetType().FullName}. "
                + "Select the container of that builder with UseContainer.");
        }
        Configure(builder);
    }
}
