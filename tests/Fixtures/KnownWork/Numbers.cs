namespace KnownWork;

public sealed class Numbers
{
    private byte[] last = [];

    public int Count { get; set; }

    public int Last => last.Length;

    public int Fibonacci(int n)
    {
        return n < 2 ? n : Fibonacci(n - 1) + Fibonacci(n - 2);
    }

    public void CatchFault()
    {
        try
        {
            Throw();
        }
        catch(InvalidOperationException)
        {
            Count++;
        }
    }

    public void Allocate(int count)
    {
        for(int i = 0; i < count; i++)
            last = new byte[1024];
    }

    public void CallPrivate()
    {
        Hidden();
    }

    private static void Throw()
    {
        throw new InvalidOperationException();
    }

    private void Hidden()
    {
        Count++;
    }
}
