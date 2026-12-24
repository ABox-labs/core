using Microsoft.Extensions.DependencyInjection;

namespace ABox.Composition.Microsoft;

internal sealed record RegisteredServices(IReadOnlyList<ServiceDescriptor> All);
