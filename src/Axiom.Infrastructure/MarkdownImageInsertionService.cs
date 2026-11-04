using System.Text;
using Axiom.Core;
using Markdig;
using Markdig.Syntax;

namespace Axiom.Infrastructure;

public sealed class MarkdownImageInsertionService
{
    public async Task<MarkdownImageInsertionReview> ReviewAsync(string             text
                                                              , int                selectionStart
                                                              , int                selectionLength
                                                              , ImageAssetSnapshot image
                                                              , string?            documentPath
                                                              , CancellationToken  cancellationToken = default)
    {
        FeatureAccess.Require(OptionalFeature.Import);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(image);
        if (selectionStart < 0 || selectionLength < 0 || selectionStart > text.Length || selectionLength > text.Length - selectionStart)
        {
            throw new ArgumentOutOfRangeException(nameof(selectionLength), "Choose a selection inside the current document.");
        }
        if (MarkdownImageReferenceService.TouchesCanonicalIdentity(text, selectionStart, selectionLength)) throw new IOException("Choose a position below the document identity line.");
        var definitions = Markdown.Parse(text).OfType<LinkReferenceDefinitionGroup>().SelectMany(group => group.Links.Values).ToArray();
        if (definitions.Any(definition => selectionStart <= definition.Span.End && selectionStart + selectionLength >= definition.Span.Start))
        {
            throw new IOException("Choose body text outside image/link reference definitions before inserting an image.");
        }
        var existing = definitions.FirstOrDefault(definition => string.Equals(definition.Label, image.ReferenceId, StringComparison.OrdinalIgnoreCase));
        var totalBytes = image.ByteCount;
        foreach (var definition in definitions.Where(definition => IsManagedReference(definition.Label)
            && !string.Equals(definition.Label, image.ReferenceId, StringComparison.OrdinalIgnoreCase)))
        {
            var original = text.Substring(definition.Span.Start, definition.Span.Length).TrimEnd('\r', '\n');
            var asset = await ImportedImageDefinitionReader.ValidateAsync(original, documentPath, cancellationToken)
                ?? throw new IOException("An existing managed image cannot be validated. Repair or reimport it before adding another image.");
            totalBytes += asset.Bytes.Length;
            if (totalBytes > 4 * 1024 * 1024) throw new IOException("Images would exceed the total 4 MiB save limit. Use smaller images or split the document.");
        }
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var definitionText = "[" + image.ReferenceId + "]: " + image.DataUri;
        var working = text;
        var start = selectionStart;
        var refresh = false;
        if (existing is not null)
        {
            var originalSpan = text.Substring(existing.Span.Start, existing.Span.Length);
            try
            {
                var verified = await ImportedImageDefinitionReader.ValidateAsync(originalSpan.TrimEnd('\r', '\n'), documentPath, cancellationToken);
                refresh = verified is null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                refresh = true;
            }
            if (refresh)
            {
                var ending = originalSpan.EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n" : originalSpan.EndsWith('\n') ? "\n" : "";
                var replacement = definitionText + ending;
                working = working.Remove(existing.Span.Start, existing.Span.Length).Insert(existing.Span.Start, replacement);
                if (existing.Span.Start < selectionStart) start += replacement.Length - existing.Span.Length;
            }
        }
        var selected = text.Substring(selectionStart, selectionLength);
        var useSelected = selectionLength > 0 && !string.IsNullOrWhiteSpace(selected) && !selected.Contains('\r') && !selected.Contains('\n') && selected.Length <= 512;
        var alt = useSelected ? selected.Trim() : image.SuggestedAltText;
        alt = alt.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("[", "\\[", StringComparison.Ordinal).Replace("]", "\\]", StringComparison.Ordinal);
        var markup = "![" + alt + "][" + image.ReferenceId + "]";
        working = working.Remove(start, selectionLength).Insert(start, markup);
        if (existing is null)
        {
            var separator = working.EndsWith(newline + newline, StringComparison.Ordinal) ? ""
                : working.EndsWith('\n') || working.EndsWith('\r') ? newline : newline + newline;
            working += separator + definitionText + newline;
        }
        if (Encoding.UTF8.GetByteCount(working) > DocumentImportService.MaximumOutputBytes) throw new IOException("Image insertion would exceed the 8 MiB document-import limit. Use a smaller image or document.");
        cancellationToken.ThrowIfCancellationRequested();
        FeatureAccess.Require(OptionalFeature.Import);
        return new(new MarkdownEditResult(working, useSelected ? start + markup.Length : start + 2, useSelected ? 0 : alt.Length, true)
                 , refresh
                 , refresh ? "An existing copy of this image changed or is unavailable. Refreshing it updates every occurrence of that image in this document; original files stay untouched." : null);
    }

    private static bool IsManagedReference(string? label)
    {
        const string prefix = "axiom-import-image-";
        return label is not null && label.StartsWith(prefix, StringComparison.Ordinal) && label.Length == prefix.Length + 64
            && label[prefix.Length..].All(character => char.IsAsciiDigit(character) || character is >= 'a' and <= 'f');
    }
}
