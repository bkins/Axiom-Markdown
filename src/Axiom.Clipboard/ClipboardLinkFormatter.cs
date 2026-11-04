namespace Axiom.Clipboard;

public static class ClipboardLinkFormatter
{
    public static string? TryFormat(string text)
    {
        var candidate = text.Trim();
        if (candidate.Length == 0 || candidate.Length > 8192 || candidate.Any(char.IsControl)
            || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https" or "mailto") || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }
        var target = uri.AbsoluteUri.Replace("<", "%3C", StringComparison.Ordinal).Replace(">", "%3E", StringComparison.Ordinal);
        var label = candidate.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("[", "\\[", StringComparison.Ordinal).Replace("]", "\\]", StringComparison.Ordinal);
        return "[" + label + "](<" + target + ">)";
    }
}
