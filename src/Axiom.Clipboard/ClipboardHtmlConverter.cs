using System.Text;
using AngleSharp.Html.Parser;
using AngleSharp.Dom;

namespace Axiom.Clipboard;

public sealed class ClipboardHtmlConverter(Func<IElement, List<string>, CancellationToken, string> render)
{
    public async Task<ClipboardHtmlConversion> ConvertAsync(string            html
                                                          , CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(html);
        if (Encoding.UTF8.GetByteCount(html) > 16 * 1024 * 1024)
        {
            throw new IOException("Clipboard HTML exceeds the 16 MiB input limit.");
        }

        var warnings = new List<string>
                       {
                           "Formatting may be simplified. Review the converted Markdown before inserting it."
                       };
        using var document = await new HtmlParser().ParseDocumentAsync(html, cancellationToken);
        if (document.All.SelectMany(element => element.Attributes).Any(attribute => attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase)
            || attribute.Name is "srcdoc" or "formaction" or "style" or "srcset"))
        {
            warnings.Add("Active attributes and inline styles are omitted.");
        }

        foreach (var link in document.QuerySelectorAll("a[href]"))
        {
            var destination = link.GetAttribute("href")!;
            if (!destination.StartsWith('#') && (!Uri.TryCreate(destination, UriKind.Absolute, out var address)
                || address.Scheme is not ("http" or "https" or "mailto") || !string.IsNullOrEmpty(address.UserInfo)))
            {
                link.RemoveAttribute("href");
                warnings.Add("Relative, local or unsafe hyperlinks were omitted; their text was retained.");
            }
        }

        var markdown = render(document.Body!, warnings, cancellationToken);
        if (string.IsNullOrWhiteSpace(markdown)) throw new IOException("Clipboard HTML contains no supported content.");
        if (Encoding.UTF8.GetByteCount(markdown) > 8 * 1024 * 1024)
        {
            throw new IOException("Converted Markdown exceeds the 8 MiB output limit.");
        }
        cancellationToken.ThrowIfCancellationRequested();
        return new(markdown, warnings.Distinct().ToArray());
    }
}
