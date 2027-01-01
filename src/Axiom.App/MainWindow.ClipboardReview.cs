using System.Text;
using System.Runtime.InteropServices;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Axiom.Core;
using Axiom.Infrastructure;
using Axiom.Clipboard;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private static readonly DataFormat<byte[]> WindowsHtmlFormat = DataFormat.CreateBytesPlatformFormat("HTML Format");
    internal Func<Task<(string? Text, byte[]? Html, ImageAssetSnapshot? Image, ImageAssetSnapshot? FileImage, IReadOnlyList<string> Warnings)>>? ClipboardReviewForReview { get; set; }
    internal Func<Task<string?>>? ClipboardImageFileForReview { get; set; }

    internal async Task<IReadOnlyDictionary<string, bool>> VerifyClipboardReadForReviewAsync()
    {
        using var transfer = Clipboard is null ? null : await Clipboard.TryGetDataAsync();
        if (transfer is null) throw new IOException("Clipboard unavailable.");
        var text = await transfer.TryGetTextAsync();
        var html = await transfer.TryGetValueAsync(WindowsHtmlFormat);
        var converted = html is null ? null : await new Axiom.Infrastructure.ClipboardHtmlConverter().ConvertAsync(ClipboardHtmlFragment.Extract(html), _lifetime.Token);
        return new Dictionary<string, bool>
               {
                   ["TextPresent"] = text is not null
                 , ["HtmlPresent"] = html is not null
                 , ["HtmlConversionSucceeded"] = converted is not null
               };
    }

    private async Task ReviewClipboardPasteAsync()
    {
        var availability = ImageInsertionAvailability();
        if (!availability.Enabled) throw new IOException(availability.Reason);
        var tab = Current!;
        var document = tab.Editor.Document;
        var version = document.Version;
        var draftKey = tab.Session.DraftKey;
        var start = tab.Editor.SelectionStart;
        var length = tab.Editor.SelectionLength;
        var (text, html, image, fileImage, captureWarnings) = await CaptureClipboardAsync();
        var choices = new List<WorkbenchClipboardChoice>();
        string? htmlWarning = null;
        if (text is not null && Encoding.UTF8.GetByteCount(text) <= DocumentImportService.MaximumOutputBytes)
        {
            choices.Add(new("text", "Plain text", text, "Insert the clipboard text without conversion."));
            var link = ClipboardLinkFormatter.TryFormat(text);
            if (link is not null) choices.Add(new("link", "Markdown link", link, "Insert this web or email address as a Markdown link."));
        }
        if (FeatureAccess.Evaluate(OptionalFeature.Import).Allowed && OperatingSystem.IsWindows())
        {
            if (html is not null)
            {
                try
                {
                    var converted = await new Axiom.Infrastructure.ClipboardHtmlConverter().ConvertAsync(ClipboardHtmlFragment.Extract(html), _lifetime.Token);
                    choices.Add(new("html", "HTML as Markdown", converted.Markdown, string.Join("\n", converted.Warnings)));
                }
                catch (IOException error)
                {
                    htmlWarning = "HTML was not offered: " + error.Message;
                }
            }
        }
        if (image is not null && FeatureAccess.Evaluate(OptionalFeature.Import).Allowed)
        {
            choices.Add(new("bitmap", "Clipboard image", "Bitmap image (" + image.ByteCount + " bytes)", "Save creates an owned image asset; the clipboard remains unchanged."));
        }
        if (fileImage is not null && FeatureAccess.Evaluate(OptionalFeature.Import).Allowed)
        {
            choices.Add(new("fileImage", "Clipboard image file", fileImage.SuggestedAltText + " (" + fileImage.ByteCount + " bytes)", "Insert a snapshot; Save creates an owned image asset and retains the original file."));
        }
        var warnings = captureWarnings.Concat(htmlWarning is null ? [] : [htmlWarning]).ToArray();
        if (choices.Count == 0) throw new IOException(warnings.Length == 0 ? "No supported text, HTML, image file or bitmap clipboard format is available." : string.Join("\n", warnings));
        if (warnings.Length > 0)
        {
            choices = choices.Select(choice => choice with { Explanation = choice.Explanation + "\n" + string.Join("\n", warnings) }).ToList();
        }
        if (!IsCurrent()) return;
        var review = new WorkbenchClipboardReviewWindow(choices);
        var selectedId = await review.ShowDialog<string?>(this);
        if (selectedId is null || !IsCurrent()) return;
        var selected = choices.Single(choice => choice.Id == selectedId);
        if (selectedId is "bitmap" or "fileImage")
        {
            await RunImageInsertionAsync(() => Task.FromResult(selectedId == "bitmap" ? image : fileImage));
            return;
        }
        if (selectedId == "html") FeatureAccess.Require(OptionalFeature.Import);
        if (Encoding.UTF8.GetByteCount(document.Text) + Encoding.UTF8.GetByteCount(selected.Preview) > DocumentImportService.MaximumOutputBytes)
        {
            throw new IOException("The paste would exceed the 8 MiB working document limit.");
        }
        using (document.RunUpdate()) document.Replace(start, length, selected.Preview);
        tab.Editor.Select(start + selected.Preview.Length, 0);
        await _documents.ProtectAsync(tab.Session);
        _status.Text = "Clipboard content inserted into the working document. Save deliberately to keep it.";

        bool IsCurrent()
        {
            return !_closing && ReferenceEquals(Current, tab) && _items.Contains(tab) && tab.Session.DraftKey == draftKey
                && ReferenceEquals(tab.Editor.Document, document) && ReferenceEquals(document.Version, version)
                && tab.Editor.SelectionStart == start && tab.Editor.SelectionLength == length;
        }
    }

    private async Task<(string? Text, byte[]? Html, ImageAssetSnapshot? Image, ImageAssetSnapshot? FileImage, IReadOnlyList<string> Warnings)> CaptureClipboardAsync()
    {
        if (Program.EditorContextProbeRoot is not null && ClipboardReviewForReview is { } fixture) return await fixture();
        using var transfer = Clipboard is null ? null : await Clipboard.TryGetDataAsync();
        if (transfer is null) throw new IOException("The clipboard is unavailable.");
        var warnings = new List<string>();
        var text = await TryCaptureAsync(() => transfer.TryGetTextAsync(), "Text");
        var html = FeatureAccess.Evaluate(OptionalFeature.Import).Allowed && OperatingSystem.IsWindows()
            ? await TryCaptureAsync(() => transfer.TryGetValueAsync(WindowsHtmlFormat), "HTML") : null;
        var image = FeatureAccess.Evaluate(OptionalFeature.Import).Allowed ? await TryCaptureAsync(async () =>
        {
            using var bitmap = await transfer.TryGetBitmapAsync();
            return bitmap is null ? null : SnapshotBitmap(bitmap);
        }, "Bitmap") : null;
        var fileImage = FeatureAccess.Evaluate(OptionalFeature.Import).Allowed ? await TryCaptureAsync(async () =>
        {
            var files = await transfer.TryGetFilesAsync();
            return files is { Length: 1 } && files[0].TryGetLocalPath() is { } path
                ? await SnapshotClipboardImageFileAsync(path) : null;
        }, "Image file") : null;
        return (text, html, image, fileImage, warnings);

        async Task<T?> TryCaptureAsync<T>(Func<Task<T?>> read, string label) where T : class
        {
            try
            {
                return await read();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException or ExternalException)
            {
                warnings.Add(label + " was not offered: " + error.Message);
                return null;
            }
        }
    }

    private async Task<ImageAssetSnapshot?> ReadClipboardImageFileAsync()
    {
        string? path;
        if (Program.EditorContextProbeRoot is not null && ClipboardImageFileForReview is { } fixture)
        {
            path = await fixture();
        }
        else
        {
            using var transfer = Clipboard is null ? null : await Clipboard.TryGetDataAsync();
            if (transfer is null) return null;
            var files = await transfer.TryGetFilesAsync();
            path = files is { Length: 1 } ? files[0].TryGetLocalPath() : null;
        }
        return path is null ? null : await SnapshotClipboardImageFileAsync(path);
    }

    private async Task<ImageAssetSnapshot?> SnapshotClipboardImageFileAsync(string path)
    {
        if (!ImageAssetSnapshotService.FilePickerPatterns.Any(pattern => Path.GetExtension(path).Equals(pattern[1..], StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }
        var snapshot = await new ImageAssetSnapshotService(_paths.Root).ReadAsync(path, _lifetime.Token);
        ValidateImageCanBeDecoded(snapshot);
        return snapshot;
    }
}
