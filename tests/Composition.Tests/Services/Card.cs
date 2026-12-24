namespace Composition.Tests.Services;

public sealed class Card(string title, Clock clock, int size = 1)
{
    public string Title => title;
    public Clock Clock => clock;
    public int Size => size;
}
