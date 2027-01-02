namespace KnownWork;

internal sealed class HiddenPart: IPart
{
    public void Work()
    {
        Times.Spin(5);
    }

    void IPart.WorkExplicitly()
    {
        Times.Spin(5);
    }
}
