using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyRecentDocumentsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var firstPath = Path.Combine(root, "First.md");
        var secondPath = Path.Combine(root, "Second.md");
        await File.WriteAllTextAsync(firstPath, "# First\n");
        await File.WriteAllTextAsync(secondPath, "# Second\n");
        await OpenAsync(firstPath);
        var first = Current!;
        first.Editor.AppendText("retained unsaved text");
        first.Editor.Select(2, 3);
        var source = first.Session.Text;
        var caret = first.Editor.CaretOffset;
        var selection = first.Editor.SelectionLength;
        var undo = first.Editor.CanUndo;
        await OpenAsync(secondPath);
        var second = Current!;
        var count = _items.Count;
        var operation = _sharedCommands.ExecuteAsync("document.recent");
        await Task.Delay(100);
        var dialog = RecentDialogForReview();
        checks["SuccessfulOpensPopulateIsolatedHistory"] = dialog.Documents.ItemCount == 2
            && RecentDocuments.Load()[0].Path == secondPath;
        checks["BackedContextHelpControlIsPresent"] = dialog.GetLogicalDescendants().OfType<Button>().Any(button => Equals(button.Content, "Help"));
        dialog.Documents.SelectedItem = dialog.Documents.ItemsSource!.Cast<WorkbenchRecentItem<RecentDocumentEntry>>()
                                              .Single(entry => entry.Key == firstPath);
        ClickRecentForReview(dialog, "Open");
        await operation;
        checks["RecentOpenReusesDirtyTabAndPreservesEditorState"] = ReferenceEquals(Current, first) && _items.Count == count
            && first.Session.IsDirty && first.Session.Text == source && first.Editor.CaretOffset == caret
            && first.Editor.SelectionLength == selection && first.Editor.CanUndo == undo;
        var missing = Path.Combine(root, "Missing.md");
        RecentDocuments.Record(missing);
        operation = _sharedCommands.ExecuteAsync("document.recent");
        await Task.Delay(100);
        dialog = RecentDialogForReview();
        dialog.Documents.SelectedItem = dialog.Documents.ItemsSource!.Cast<WorkbenchRecentItem<RecentDocumentEntry>>()
                                              .Single(entry => entry.Key == missing);
        ClickRecentForReview(dialog, "Open");
        await operation;
        checks["MissingDocumentKeepsHistoryAndCurrentDirtyTab"] = ReferenceEquals(Current, first) && _items.Count == count
            && _status.Text!.Contains("unavailable", StringComparison.Ordinal) && RecentDocuments.Load().Any(entry => entry.Path == missing);
        operation = _sharedCommands.ExecuteAsync("document.recent");
        await Task.Delay(100);
        dialog = RecentDialogForReview();
        dialog.Documents.SelectedItem = dialog.Documents.ItemsSource!.Cast<WorkbenchRecentItem<RecentDocumentEntry>>()
                                              .Single(entry => entry.Key == firstPath);
        ClickRecentForReview(dialog, "Remove selected");
        checks["RemoveForgetsOnlySelectedHistoryEntry"] = !RecentDocuments.Load().Any(entry => entry.Path == firstPath)
            && File.Exists(firstPath) && ReferenceEquals(Current, first) && _items.Contains(second) && first.Session.Text == source;
        ClickRecentForReview(dialog, "Clear history");
        checks["ClearHistoryRetainsDocumentsAndDirtyEditor"] = RecentDocuments.Load().Count == 0 && dialog.Documents.ItemCount == 0
            && File.Exists(firstPath) && File.Exists(secondPath) && _items.Count == count && first.Session.Text == source && first.Session.IsDirty;
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)dialog.ClientSize.Width, (int)dialog.ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(dialog);
            bitmap.Save(Path.Combine(root, "recent-history.png"), PngBitmapEncoderOptions.Default);
        }
        ClickRecentForReview(dialog, "Cancel");
        await operation;
        RecentDocuments.Record(secondPath);
        var history = File.ReadAllText(Path.Combine(_paths.Root, "recent-documents.json"));
        operation = _sharedCommands.ExecuteAsync("document.recent");
        await Task.Delay(100);
        ClickRecentForReview(RecentDialogForReview(), "Cancel");
        await operation;
        checks["CancelLeavesHistoryAndSourceUnchanged"] = history == File.ReadAllText(Path.Combine(_paths.Root, "recent-documents.json"))
            && first.Session.Text == source && await File.ReadAllTextAsync(firstPath) == "# First\n";
        second.Editor.AppendText("saved addition");
        await SaveAsync(second, false);
        checks["SuccessfulSaveUpdatesHistoryWithoutSavingAnotherDirtyTab"] = RecentDocuments.Load()[0].Path == secondPath
            && !second.Session.IsDirty && first.Session.IsDirty && first.Session.Text == source;
        var failed = Path.Combine(root, "Failed.md");
        try
        {
            await OpenAsync(failed);
        }
        catch (IOException)
        {
        }
        checks["FailedOpenDoesNotEnterHistory"] = !RecentDocuments.Load().Any(entry => entry.Path == failed)
            && _items.Count == count;
        return checks;
    }

    private WorkbenchRecentWindow<RecentDocumentEntry> RecentDialogForReview()
    {
        return OwnedWindows.OfType<WorkbenchRecentWindow<RecentDocumentEntry>>().Single();
    }

    private static void ClickRecentForReview(Window dialog, string label)
    {
        dialog.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
