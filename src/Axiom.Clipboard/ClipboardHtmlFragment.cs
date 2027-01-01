using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Axiom.Clipboard;

public static partial class ClipboardHtmlFragment
{
    public static string Extract(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (payload.Length > 16 * 1024 * 1024) throw new IOException("Clipboard HTML exceeds the 16 MiB input limit.");
        var length = payload.Length;
        while (length > 0 && payload[length - 1] == 0) length--;
        var header = Encoding.ASCII.GetString(payload, 0, Math.Min(length, 4096));
        var startMatch = StartFragment().Match(header);
        var endMatch = EndFragment().Match(header);
        var start = 0;
        var end = length;
        if (startMatch.Success || endMatch.Success || header.StartsWith("Version:", StringComparison.OrdinalIgnoreCase))
        {
            if (!startMatch.Success || !endMatch.Success
                || !int.TryParse(startMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out start)
                || !int.TryParse(endMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out end)
                || start < Math.Max(startMatch.Index + startMatch.Length, endMatch.Index + endMatch.Length)
                || start >= end || end > length)
            {
                throw new IOException("Clipboard HTML fragment boundaries are invalid.");
            }
        }
        try
        {
            return new UTF8Encoding(false, true).GetString(payload, start, end - start);
        }
        catch (DecoderFallbackException error)
        {
            throw new IOException("Clipboard HTML is not valid UTF-8.", error);
        }
    }

    [GeneratedRegex(@"(?im)^StartFragment:(\d+)[ \t]*\r?$")]
    private static partial Regex StartFragment();

    [GeneratedRegex(@"(?im)^EndFragment:(\d+)[ \t]*\r?$")]
    private static partial Regex EndFragment();
}
