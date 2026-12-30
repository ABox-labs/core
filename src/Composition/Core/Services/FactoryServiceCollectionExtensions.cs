using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Services;

public static class FactoryServiceCollectionExtensions
{
    public static IServiceCollection AddFactory<TArgument, TResult>(this IServiceCollection services) where TResult : class
    {
        ObjectFactory create = ActivatorUtilities.CreateFactory(typeof(TResult), [typeof(TArgument)]);
        return services.AddTransient<Func<TArgument, TResult>>(provider => argument => (TResult)create(provider, [argument]));
    }

    public static IServiceCollection AddFactory<TFirst, TSecond, TResult>(this IServiceCollection services) where TResult : class
    {
        ObjectFactory create = ActivatorUtilities.CreateFactory(typeof(TResult), [typeof(TFirst), typeof(TSecond)]);
        return services.AddTransient<Func<TFirst, TSecond, TResult>>(provider => (first, second) => (TResult)create(provider, [first, second]));
    }
}
