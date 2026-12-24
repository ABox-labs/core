using ABox.Messages.Envelopes.Results;

namespace Messages.Tests.Model;

public sealed class ResultTests
{
    private static readonly Error error = new("note.empty", "Write a text.");

    [Test]
    public void An_error_as_the_value_of_an_object_result_is_a_failure()
    {
        object value = error;

        Result<object> result = value;

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(error));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void A_value_or_an_error_in_one_expression_keeps_the_error()
    {
        Result<object?> Read(bool fail, object? value) => fail ? error : value;

        Assert.That(Read(true, "text").Error, Is.EqualTo(error));
        Assert.That(Read(false, "text").Value, Is.EqualTo("text"));
        Assert.That(Read(false, null).IsSuccess, Is.True);
    }
}
