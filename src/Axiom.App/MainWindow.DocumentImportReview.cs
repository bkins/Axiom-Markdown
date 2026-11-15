using Avalonia.Controls;
using Avalonia.Interactivity;
using Axiom.Core;
using Axiom.Infrastructure;
using Axiom.Ui;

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

            const string template = "<!-- axiom:documentId=160b6a64-f6a8-40e4-8401-b7e8f69d2369 -->\r\n# {{title}}\r\n{{date}}";
            var templatePath = Path.Combine(root, "plain-template.markdown");
            await File.WriteAllTextAsync(templatePath, template);
            TemplatePathForTesting = _ => Task.FromResult<string?>(templatePath);
            var countBeforeTemplate = _items.Count;
            operation = CreateUnsavedFromTemplateAsync();
            var templateReview = await WaitForLinkDialogForReviewAsync<WorkbenchPlainTemplateWindow>();
            checks["PlainTemplateReviewExpandsTitleDateAndRemovesIdentity"] = templateReview.Preview.Text!.Contains("# plain-template", StringComparison.Ordinal)
                && templateReview.Preview.Text.Contains(DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd"), StringComparison.Ordinal)
                && !templateReview.ExpandedText.Contains("axiom:documentId=", StringComparison.Ordinal);
            templateReview.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            checks["CancelPlainTemplatePreservesTabsAndSource"] = _items.Count == countBeforeTemplate
                && await File.ReadAllTextAsync(templatePath) == template;
            operation = CreateUnsavedFromTemplateAsync();
            templateReview = await WaitForLinkDialogForReviewAsync<WorkbenchPlainTemplateWindow>();
            templateReview.CreateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            var createdTemplate = Current!;
            var templateDrafts = await _state.GetRecoverableDraftsAsync();
            checks["AcceptedPlainTemplateCreatesProtectedOrdinaryUnsavedBuffer"] = _items.Count == countBeforeTemplate + 1
                && createdTemplate.Session.Path is null && createdTemplate.Session.IsDirty && createdTemplate.Session.DocumentId is null
                && templateDrafts.Any(draft => draft.DraftKey == createdTemplate.Session.DraftKey && draft.Text == createdTemplate.Session.Text);
            checks["AcceptedPlainTemplatePreservesSourceAndOtherDirtyBuffer"] = await File.ReadAllTextAsync(templatePath) == template
                && existing.Session.Text == originalBuffer;
        }
        finally
        {
            FeatureAccess.Initialize(feature => previous[feature]);
        }
        return checks;
    }
}
