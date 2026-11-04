using AngleSharp.Dom;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class ClipboardHtmlConverter
{
    public async Task<Axiom.Clipboard.ClipboardHtmlConversion> ConvertAsync(string            html
                                                                          , CancellationToken cancellationToken = default)
    {
        FeatureAccess.Require(OptionalFeature.Import);
        var converter = new Axiom.Clipboard.ClipboardHtmlConverter(Render);
        var result = await converter.ConvertAsync(html, cancellationToken);
        FeatureAccess.Require(OptionalFeature.Import);
        return result;
    }

    private static string Render(IElement          body
                               , List<string>      warnings
                               , CancellationToken cancellationToken)
    {
        var writer = new ImportMarkdownWriter(Path.Combine(Path.GetTempPath(), "axiom-clipboard.html"), warnings, cancellationToken)
                     {
                         ReadImage = _ => null
                     };
        return writer.Write(body);
    }
}
