using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using AvaloniaEdit.Editing;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal Func<Task<string?>>? ImagePathForReview { get; set; }
    internal Func<Task<Bitmap?>>? ClipboardImageForReview { get; set; }
    private ImageAssetSnapshot? _shortcutClipboardImage;

    private Task InsertImageAsync() => RunImageInsertionAsync(AcquireSelectedImageAsync);
    private Task PasteImageAsync()
    {
        if (_shortcutClipboardImage is { } image)
        {
            return RunImageInsertionAsync(() => Task.FromResult<ImageAssetSnapshot?>(image));
        }

        return RunImageInsertionAsync(AcquireClipboardImageAsync);
    }

    private WorkbenchCommandAvailability ImageInsertionAvailability()
    {
        if (Current is not { } tab || tab.Editor.IsReadOnly || tab.Session.Conflict is not null)
        {
            return new(false, "Open an editable document and resolve its conflict first.");
        }
        if (tab.Editor.TextArea.Selection is RectangleSelection) return new(false, "Choose a linear selection before inserting an image.");
        if (MarkdownImageReferenceService.TouchesCanonicalIdentity(tab.Session.Text, tab.Editor.SelectionStart, tab.Editor.SelectionLength))
        {
            return new(false, "Choose a position below the document identity line.");
        }
        return WorkbenchCommandAvailability.Available;
    }

    private async Task<ImageAssetSnapshot?> AcquireSelectedImageAsync()
    {
        string? path;
        if (Program.EditorContextProbeRoot is not null && ImagePathForReview is { } fixture) path = await fixture();
        else
        {
            var selected = await WorkbenchImagePicker.SelectAsync(this, "Insert an image snapshot", ImageAssetSnapshotService.FilePickerPatterns, _folder);
            if (selected is null) return null;
            path = selected.TryGetLocalPath() ?? throw new IOException("The selected image is not available as a local file.");
        }
        if (path is null) return null;
        var snapshot = await new ImageAssetSnapshotService(_paths.Root).ReadAsync(path, _lifetime.Token);
        ValidateImageCanBeDecoded(snapshot);
        return snapshot;
    }

    private static void ValidateImageCanBeDecoded(ImageAssetSnapshot snapshot)
    {
        var encoded = snapshot.DataUri[(snapshot.DataUri.IndexOf(',') + 1)..];
        try
        {
            using var stream = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
            using var decoded = new Bitmap(stream);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException)
        {
            throw new IOException("The selected image could not be decoded. Choose a valid image file.", error);
        }
    }

    private async Task<ImageAssetSnapshot?> AcquireClipboardImageAsync()
    {
        using var bitmap = await ReadClipboardBitmapAsync();
        if (bitmap is not null) return SnapshotBitmap(bitmap);
        var fileImage = await ReadClipboardImageFileAsync();
        if (fileImage is not null) return fileImage;
        _status.Text = "No supported bitmap or image file is available on the clipboard. Use Insert image to choose a local file.";
        return null;
    }

    private Task<Bitmap?> ReadClipboardBitmapAsync()
    {
        if (Program.EditorContextProbeRoot is not null && ClipboardImageForReview is { } fixture)
        {
            return fixture();
        }

        return Clipboard is { } clipboard ? clipboard.TryGetBitmapAsync() : Task.FromResult<Bitmap?>(null);
    }

    private static ImageAssetSnapshot SnapshotBitmap(Bitmap bitmap)
    {
        if (bitmap.PixelSize.Width > 8192 || bitmap.PixelSize.Height > 8192 || (long)bitmap.PixelSize.Width * bitmap.PixelSize.Height > 16_000_000)
        {
            throw new IOException("Clipboard image exceeds 8,192 pixels per side or 16 million pixels. Resize it before insertion.");
        }
        using var encoded = new MemoryStream();
        bitmap.Save(encoded, PngBitmapEncoderOptions.Default);
        return ImageAssetSnapshotService.FromBytes(encoded.ToArray(), "clipboard image.png");
    }

    private async Task RunImageInsertionAsync(Func<Task<ImageAssetSnapshot?>> acquire)
    {
        FeatureAccess.Require(OptionalFeature.Import);
        var availability = ImageInsertionAvailability();
        if (!availability.Enabled) throw new IOException(availability.Reason);
        var tab = Current!;
        var document = tab.Editor.Document;
        var version = document.Version;
        var draftKey = tab.Session.DraftKey;
        var source = tab.Session.Text;
        var start = tab.Editor.SelectionStart;
        var length = tab.Editor.SelectionLength;
        var enabled = tab.Editor.IsEnabled;
        tab.Editor.IsEnabled = false;
        try
        {
            var image = await acquire();
            if (image is null) return;
            if (!IsCurrent())
            {
                _status.Text = "Image insertion canceled because the target document changed; working buffers retained.";
                return;
            }
            var review = await new MarkdownImageInsertionService().ReviewAsync(source, start, length, image, tab.Session.Path, _lifetime.Token);
            if (!IsCurrent()) return;
            if (review.RequiresReferenceRefresh)
            {
                var warning = review.Warning ?? throw new InvalidOperationException("Image refresh requires a warning.");
                var choice = await ChoiceDialog.ShowAsync(this, "Refresh existing image data?", warning, "Refresh image", "Cancel");
                if (choice != "Refresh image") return;
            }
            if (!IsCurrent()) return;
            FeatureAccess.Require(OptionalFeature.Import);
            using (document.RunUpdate()) document.Replace(0, document.TextLength, review.Edit.Text);
            tab.Editor.Select(review.Edit.SelectionStart, review.Edit.SelectionLength);
            await _documents.ProtectAsync(tab.Session);
            _status.Text = "Image inserted in working text. Save deliberately to create owned image files; Undo removes the insertion.";
        }
        finally
        {
            if (_items.Contains(tab)) tab.Editor.IsEnabled = enabled;
            if (ReferenceEquals(Current, tab) && !_closing) tab.Editor.TextArea.Focus();
        }

        bool IsCurrent()
        {
            return !_closing && ReferenceEquals(Current, tab) && _items.Contains(tab) && tab.Session.DraftKey == draftKey
                && ReferenceEquals(tab.Editor.Document, document) && ReferenceEquals(document.Version, version);
        }
    }
}
