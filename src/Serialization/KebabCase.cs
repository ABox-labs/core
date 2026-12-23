using System.Text;

namespace ABox.Serialization;

internal static class KebabCase
{
    public static string Of(string name)
    {
        StringBuilder text = new StringBuilder();
        for(int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            bool nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
            if(i > 0 && char.IsUpper(c) && (!char.IsUpper(name[i - 1]) || nextIsLower))
            {
                text.Append('-');
            }
            text.Append(char.ToLowerInvariant(c));
        }
        return text.ToString();
    }

    public static string ToPascal(string kebab)
    {
        return string.Concat(kebab.Split('-').Where(part => part.Length > 0)
            .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
    }
}
