using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Services;

public class Registrations
{
    internal Registrations(IServiceCollection services)
    {
        Services = services;
    }

    public IServiceCollection Services { get; }

    public void Single<TService>() where TService : class
    {
        Services.AddSingleton<TService>();
    }

    public void Single<TService, TImplementation>() where TService : class where TImplementation : class, TService
    {
        Services.AddSingleton<TService, TImplementation>();
    }

    public void Single<TService>(TService instance) where TService : class
    {
        Services.AddSingleton(instance);
    }

    public void Single<TService>(Func<IServiceProvider, TService> create) where TService : class
    {
        Services.AddSingleton(create);
    }

    public void Scoped<TService>() where TService : class
    {
        Services.AddScoped<TService>();
    }

    public void Scoped<TService, TImplementation>() where TService : class where TImplementation : class, TService
    {
        Services.AddScoped<TService, TImplementation>();
    }

    public void Scoped<TService>(Func<IServiceProvider, TService> create) where TService : class
    {
        Services.AddScoped(create);
    }

    public void Transient<TService>() where TService : class
    {
        Services.AddTransient<TService>();
    }

    public void Transient<TService, TImplementation>() where TService : class where TImplementation : class, TService
    {
        Services.AddTransient<TService, TImplementation>();
    }

    public void Transient<TService>(Func<IServiceProvider, TService> create) where TService : class
    {
        Services.AddTransient(create);
    }

    public void Factory<TArgument, TResult>() where TResult : class
    {
        ObjectFactory create = ActivatorUtilities.CreateFactory(typeof(TResult), [typeof(TArgument)]);
        Services.AddTransient<Func<TArgument, TResult>>(provider => argument => (TResult)create(provider, [argument]));
    }

    public void Factory<TFirst, TSecond, TResult>() where TResult : class
    {
        ObjectFactory create = ActivatorUtilities.CreateFactory(typeof(TResult), [typeof(TFirst), typeof(TSecond)]);
        Services.AddTransient<Func<TFirst, TSecond, TResult>>(provider => (first, second) => (TResult)create(provider, [first, second]));
    }
}
