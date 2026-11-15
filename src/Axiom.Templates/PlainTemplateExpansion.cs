using System.Globalization;
using System.Text;

namespace Axiom.Templates;

public static class PlainTemplateExpansion
{
    public const int MaximumExpandedCharacters = 4 * 1024 * 1024;

    public static string Expand(string             template
                              , string             title
                              , DateOnly           date
                              , Func<string, bool> hasSourceIdentity)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(hasSourceIdentity);
        if (title.Contains('\r') || title.Contains('\n'))
            throw new ArgumentException("The document title must fit on one line.", nameof(title));

        if (hasSourceIdentity(template))
        {
            var newline = template.IndexOf('\n');
            template = newline < 0 ? string.Empty : template[(newline + 1)..];
        }

        var output = new StringBuilder(Math.Min(template.Length, MaximumExpandedCharacters));
        for (var position = 0; position < template.Length;)
        {
            if (template.AsSpan(position).StartsWith("{{title}}", StringComparison.Ordinal))
            {
                AppendBounded(output, title);
                position += 9;
            }
            else if (template.AsSpan(position).StartsWith("{{date}}", StringComparison.Ordinal))
            {
                AppendBounded(output, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                position += 8;
            }
            else
            {
                if (output.Length == MaximumExpandedCharacters)
                    throw new ArgumentException("The expanded template exceeds the 4 Mi character limit.", nameof(template));
                output.Append(template[position++]);
            }
        }

        return output.ToString();
    }

    private static void AppendBounded(StringBuilder output, string value)
    {
        if (value.Length > MaximumExpandedCharacters - output.Length)
            throw new ArgumentException("The expanded template exceeds the 4 Mi character limit.", nameof(value));
        output.Append(value);
    }
}
