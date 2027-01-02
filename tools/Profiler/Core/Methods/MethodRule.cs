namespace ABox.Profiler.Methods;

internal sealed class MethodRule(MethodChoice choice, string[] details)
{
    public string[] Details { get; set; } = details;

    public bool Measures(MethodFacts facts)
    {
        return IsChosen(facts) || Details.Any(facts.Name.Contains);
    }

    private bool IsChosen(MethodFacts facts)
    {
        return choice switch
        {
            MethodChoice.All => true,
            MethodChoice.Entry => facts.IsEntryPoint && !facts.IsSmallMember,
            _ => false,
        };
    }
}
