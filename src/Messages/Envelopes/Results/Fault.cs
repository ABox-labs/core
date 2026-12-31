namespace ABox.Messages.Envelopes.Results;

internal sealed record Fault(Exception Exception, string Message): Error(FaultCode, Message)
{
    internal const string FaultCode = "Fault";

    internal static Fault Of(Exception exception)
    {
        return new(exception, exception.Message);
    }
}
