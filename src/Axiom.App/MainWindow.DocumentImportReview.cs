using Avalonia.Controls;
using Avalonia.Interactivity;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyDocumentImportForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var previous = Enum.GetValues<OptionalFeature>().ToDictionary(feature => feature, FeatureAccess.Evaluate);
        FeatureAccess.Initialize(feature => feature is OptionalFeature.Import or OptionalFeature.Export ? new(true, "isolated review") : previous[feature]);
        try
        {
            var sourcePath = Path.Combine(root, "import-source.html");
            var imagePath = Path.Combine(root, "import-image.png");
            const string source = "<h1>Imported</h1><p onclick='bad()'>retained</p><img src='import-image.png' alt='fixture'>";
            await File.WriteAllTextAsync(sourcePath, source);
            await File.WriteAllBytesAsync(imagePath, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aBv8AAAAASUVORK5CYII="));
            var existing = Current!;
            existing.Editor.AppendText(" unsaved before import");
            var originalBuffer = existing.Session.Text;
            var count = _items.Count;
            var operation = ImportPathAsync(sourcePath);
            var review = await WaitForLinkDialogForReviewAsync<DocumentImportPreviewWindow>();
            checks["ImportPreviewShowsWarningsAndEmbeddedImage"] = review.Warnings.Text!.Contains("sanitization", StringComparison.OrdinalIgnoreCase)
                && review.Preview.Text!.Contains("data:image/png;base64,", StringComparison.Ordinal);
            review.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            checks["CancelImportPreservesExistingDraftAndOriginal"] = _items.Count == count && existing.Session.Text == originalBuffer
                && await File.ReadAllTextAsync(sourcePath) == source;
            operation = ImportPathAsync(sourcePath);
            review = await WaitForLinkDialogForReviewAsync<DocumentImportPreviewWindow>();
            review.OpenButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            var imported = Current!;
            var drafts = await _state.GetRecoverableDraftsAsync();
            checks["AcceptedImportIsUnsavedAndProtected"] = _items.Count == count + 1 && imported.Session.Path is null
                && imported.Session.IsDirty && drafts.Any(draft => draft.DraftKey == imported.Session.DraftKey && draft.Text == imported.Session.Text);
            checks["ImportRetainsOriginalAndExistingDirtyBuffer"] = existing.Session.Text == originalBuffer && await File.ReadAllTextAsync(sourcePath) == source;
            var wordPath = Path.Combine(root, "import-source.docx");
            await new DocumentExportService().WriteAsync(new ExportSnapshot("# Word fixture\n\nLocal content", null)
                                                       , wordPath, false, [], _paths.Root);
            var wordBytes = await File.ReadAllBytesAsync(wordPath);
            var countBeforeWord = _items.Count;
            operation = ImportPathAsync(wordPath);
            review = await WaitForLinkDialogForReviewAsync<DocumentImportPreviewWindow>();
            checks["WordImportUsesTheSharedPreview"] = review.Preview.Text!.Contains("Word fixture", StringComparison.Ordinal);
            review.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            checks["CancelWordImportRetainsSourceBytesAndTabs"] = _items.Count == countBeforeWord
                && (await File.ReadAllBytesAsync(wordPath)).SequenceEqual(wordBytes);
        }
        finally
        {
            FeatureAccess.Initialize(feature => previous[feature]);
        }
        return checks;
    }
}
