namespace ABox.Messages.Messages;

[AttributeUsage(AttributeTargets.Assembly)]
public abstract class KeyRuleAttribute: Attribute
{
    public abstract string KeyOf(Type message, string defaultKey);
}
