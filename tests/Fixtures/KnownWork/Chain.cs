namespace KnownWork;

public sealed class Chain(string wait)
{
    public async Task A()
    {
        await B();
    }

    public async Task B()
    {
        await C();
    }

    public void E() { }

    public void F() { }

    private async Task C()
    {
        await D();
        F();
    }

    private async Task D()
    {
        if(wait == "before")
            await Task.Delay(20);
        E();
        if(wait == "after")
            await Task.Delay(20);
    }
}
