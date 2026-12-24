namespace Composition.Tests.Services;

public sealed class Page(Clock clock)
{
    public Clock Clock => clock;
}
