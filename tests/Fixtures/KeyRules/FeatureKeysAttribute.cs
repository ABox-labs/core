using ABox.Messages.Messages;

[assembly: KeyRules.FeatureKeys]

namespace KeyRules;

public sealed class FeatureKeysAttribute: KeyRuleAttribute
{
    public override string KeyOf(Type message, string defaultKey)
    {
        return message.Namespace?.Split('.') is [_, "Features", var feature, ..]
            ? $"{KebabCase.Of(feature)}/{MessageKeys.NameOf(defaultKey)}"
            : defaultKey;
    }
}
