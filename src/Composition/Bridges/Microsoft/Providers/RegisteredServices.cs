using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft.Providers;

internal sealed record RegisteredServices(IReadOnlyList<ServiceDescriptor> All);
