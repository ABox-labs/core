using ABox.Serialization.Converters;
using ABox.Serialization.Converters.Json;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ABox.Serialization;

public static class SerializerServiceCollectionExtensions
{
    public static IServiceCollection AddSerializer(this IServiceCollection services, TypesOf types)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormat, JsonFormat>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormat, StateFormat>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<Converter, MessageConverter>());
        foreach(Type type in types.Declared)
        {
            if(type.IsSubclassOf(typeof(Converter)))
            {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(Converter), type));
            }
            else if(typeof(IFormat).IsAssignableFrom(type))
            {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(IFormat), type));
            }
        }
        services.TryAddSingleton(types);
        services.TryAddSingleton<ISerializer, Serializer>();
        return services;
    }
}
