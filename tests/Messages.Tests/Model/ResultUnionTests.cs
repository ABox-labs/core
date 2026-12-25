using ABox.Messages.Envelopes.Results;

namespace Messages.Tests.Model;

public sealed class ResultUnionTests
{
    private static readonly Error error = new("note.empty", "Write a text.");

    [Test]
    public void A_switch_reads_the_value_or_the_error_with_no_default_arm()
    {
        static string Read(Result<int> result)
        {
            return result switch
            {
                int value => $"value {value}",
                Error failure => $"error {failure.Code}",
            };
        }

        Assert.That(Read(3), Is.EqualTo("value 3"));
        Assert.That(Read(error), Is.EqualTo("error note.empty"));
    }

    [Test]
    public void A_null_value_matches_the_null_pattern_and_is_a_success()
    {
        Result<string?> result = (string?)null;

        Assert.That(result is null, Is.True);
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void A_value_with_an_interface_type_converts_to_a_result()
    {
        IReadOnlyList<int> values = [1, 2];

        Result<IReadOnlyList<int>> result = values;

        Assert.That(result.Value, Is.SameAs(values));
    }

    [Test]
    public void An_error_as_the_value_of_an_object_result_matches_the_error_pattern()
    {
        object value = error;

        Result<object> result = value;

        Assert.That(result is Error, Is.True);
    }
}
