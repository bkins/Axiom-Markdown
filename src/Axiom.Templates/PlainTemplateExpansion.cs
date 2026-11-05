using System.Globalization;
using System.Text;

namespace Axiom.Templates;

public static class PlainTemplateExpansion
{
    public static string Expand(string             template
                              , string             title
                              , DateOnly           date
                              , Func<string, bool> hasSourceIdentity)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(hasSourceIdentity);
        if (title.Contains('\r') || title.Contains('\n')) throw new ArgumentException("The document title must fit on one line.", nameof(title));
        if (hasSourceIdentity(template))
        {
            var newline = template.IndexOf('\n');
            template = newline < 0 ? "" : template[(newline + 1)..];
        }
        var output = new StringBuilder(template.Length);
        for (var position = 0; position < template.Length;)
        {
            if (template.AsSpan(position).StartsWith("{{title}}", StringComparison.Ordinal))
            {
                output.Append(title);
                position += 9;
            }
            else if (template.AsSpan(position).StartsWith("{{date}}", StringComparison.Ordinal))
            {
                output.Append(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                position += 8;
            }
            else output.Append(template[position++]);
        }
        return output.ToString();
    }
}
