using ABox.Composition.Installers;
using ABox.Serialization.Converters;
using ABox.Serialization.Converters.Json;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ABox.Serialization;

public sealed class SerializationInstaller: Installer
{
    protected override void Install(IServiceCollection services)
    {
        TypesOf types = TypesOf.In(services) ?? throw new InvalidOperationException(
            $"{nameof(SerializationInstaller)} has no type scan to read. Call AddTypeScan before Install.");
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormat, JsonFormat>());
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
        services.TryAddSingleton<ISerializer, Serializer>();
    }
}
