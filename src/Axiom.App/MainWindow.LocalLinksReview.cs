using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyLocalLinksForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var unsaved = Current!;
        await FollowLocalDocumentLinkAsync("Target.md", unsaved, false);
        checks["UnsavedDocumentWithoutFolderExplainsRequiredLocation"] = ReferenceEquals(Current, unsaved) && unsaved.Session.Path is null
            && _status.Text!.StartsWith("Save the document or open a workspace", StringComparison.Ordinal);
        var workspace = Path.Combine(root, "workspace");
        var nested = Path.Combine(workspace, "Nested");
        var other = Path.Combine(workspace, "Other");
        Directory.CreateDirectory(nested);
        Directory.CreateDirectory(other);
        var sourcePath = Path.Combine(workspace, "Source.md");
        var targetPath = Path.Combine(nested, "Target.md");
        var otherPath = Path.Combine(other, "Target.md");
        var identity = Guid.NewGuid();
        var savedTarget = DocumentIdCodec.Enroll("# Saved title\n\n## Saved heading\n", identity);
        const string savedSource = "# Source\n\n[Target](Nested/Target.md#live-heading)\n";
        await File.WriteAllTextAsync(sourcePath, savedSource);
        await File.WriteAllTextAsync(targetPath, savedTarget);
        await File.WriteAllTextAsync(otherPath, "# Other title\n");
        await SetFolderAsync(workspace);
        await OpenAsync(targetPath);
        var target = Current!;
        target.Editor.Document.Replace(target.Session.Text.IndexOf("Saved title", StringComparison.Ordinal), "Saved title".Length, "Unsaved title");
        target.Editor.AppendText("\n## Live heading\n\nretained target edits\n");
        var targetSource = target.Session.Text;
        var targetDocument = target.Editor.Document;
        await OpenAsync(sourcePath);
        var source = Current!;
        source.Editor.AppendText("\nretained source edits");
        var sourceText = source.Session.Text;
        await PreviewConditionForReviewAsync(source, "document.querySelector('h1') !== null");
        await WaitForLocationAcknowledgmentForReviewAsync(source);
        await FollowLinkAsync(new Uri($"axiom-link://follow/{source.Token}/0"));
        var heading = new MarkdownStructureService().Parse(targetSource).FindHeading("live-heading")!;
        checks["RenderedRelativeLinkUsesTheDirtyTargetHeadingAndExistingEditor"] = ReferenceEquals(Current, target)
            && target.Editor.CaretOffset == heading.Source.Offset && ReferenceEquals(target.Editor.Document, targetDocument)
            && await PreviewConditionForReviewAsync(target, "document.getElementById('live-heading') !== null");
        await _sharedCommands.ExecuteAsync("navigation.back");
        checks["LinkHistoryReturnsWithoutSavingEitherDirtyBuffer"] = ReferenceEquals(Current, source) && source.Session.Text == sourceText
            && target.Session.Text == targetSource && source.Session.IsDirty && target.Session.IsDirty;
        var ambiguous = FollowLocalDocumentLinkAsync(WikiLinkResolver.Prefix + Uri.EscapeDataString("Target"), source, true);
        var chooser = await WaitForLinkDialogForReviewAsync<WorkbenchDocumentChoiceWindow>();
        checks["AmbiguousWikiTargetsHaveNoAutomaticSelection"] = chooser.Candidates.ItemCount == 2 && chooser.Candidates.SelectedItem is null && !chooser.OpenButton.IsEnabled;
        chooser.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await ambiguous;
        checks["CancelingAmbiguityRetainsTheCurrentDirtySource"] = ReferenceEquals(Current, source) && source.Session.Text == sourceText;
        var stale = FollowLocalDocumentLinkAsync(WikiLinkResolver.Prefix + Uri.EscapeDataString("Target"), source, true);
        chooser = await WaitForLinkDialogForReviewAsync<WorkbenchDocumentChoiceWindow>();
        source.Editor.AppendText("\nchanged while target choice was open");
        sourceText = source.Session.Text;
        chooser.Candidates.SelectedItem = otherPath;
        chooser.OpenButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await stale;
        checks["ChangedSourceInvalidatesAnOutstandingWikiChoice"] = ReferenceEquals(Current, source) && source.Session.Text == sourceText;
        var selected = FollowLocalDocumentLinkAsync(WikiLinkResolver.Prefix + Uri.EscapeDataString("Target"), source, true);
        chooser = await WaitForLinkDialogForReviewAsync<WorkbenchDocumentChoiceWindow>();
        chooser.Candidates.SelectedItem = otherPath;
        chooser.OpenButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await selected;
        checks["ExplicitWikiChoiceOpensOnlyTheSelectedDocument"] = SamePath(Current?.Session.Path, otherPath);
        await OpenAsync(sourcePath);
        await FollowLocalDocumentLinkAsync(WikiLinkResolver.Prefix + Uri.EscapeDataString("Unsaved title#Live heading"), source, true);
        checks["WikiTitleAndHeadingComeFromTheCurrentUnsavedBuffer"] = ReferenceEquals(Current, target) && target.Editor.CaretOffset == heading.Source.Offset;
        await OpenAsync(sourcePath);
        await FollowLocalDocumentLinkAsync(WikiLinkResolver.Prefix + Uri.EscapeDataString("id:" + identity), source, true);
        checks["RetainedIdentityWikiLookupDoesNotEnrollOrRewriteMarkdown"] = ReferenceEquals(Current, target) && target.Session.Text == targetSource;
        await OpenAsync(sourcePath);
        var missingHeading = FollowLocalDocumentLinkAsync("Nested/Target.md#missing", source, false);
        var dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Cancel");
        await missingHeading;
        checks["MissingHeadingRequiresAnExplicitOpenDocumentChoice"] = ReferenceEquals(Current, source) && source.Session.Text == sourceText;
        var openMissing = FollowLocalDocumentLinkAsync("Nested/Target.md#missing", source, false);
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Open document");
        await openMissing;
        checks["ExplicitMissingHeadingChoiceOpensAtDocumentStart"] = ReferenceEquals(Current, target) && target.Editor.CaretOffset == 0;
        await OpenAsync(sourcePath);
        await FollowLocalDocumentLinkAsync("../outside.md", source, false);
        checks["RelativeTraversalOutsideTheActiveFolderIsRefused"] = ReferenceEquals(Current, source) && _status.Text!.Contains("leaves the active workspace", StringComparison.Ordinal);
        await FollowLocalDocumentLinkAsync("missing.md", source, false);
        checks["MissingTargetsAreExplainedWithoutCreatingFiles"] = ReferenceEquals(Current, source) && !File.Exists(Path.Combine(workspace, "missing.md"));
        _tabs.SelectedItem = unsaved;
        await FollowLocalDocumentLinkAsync("Nested/Target.md#live-heading", unsaved, false);
        checks["UnsavedDocumentWithFolderCanFollowAnExplicitRelativeTarget"] = ReferenceEquals(Current, target) && unsaved.Session.Path is null && target.Editor.CaretOffset == heading.Source.Offset;
        var standaloneFolder = Path.Combine(root, "standalone");
        Directory.CreateDirectory(standaloneFolder);
        var standaloneSource = Path.Combine(standaloneFolder, "Source.md");
        var standaloneTarget = Path.Combine(standaloneFolder, "Destination.md");
        await File.WriteAllTextAsync(standaloneSource, "# Standalone source\n");
        await File.WriteAllTextAsync(standaloneTarget, "# Standalone target\n\n## Heading\n");
        await OpenAsync(standaloneSource);
        await FollowLocalDocumentLinkAsync("Destination.md#heading", Current!, false);
        checks["SavedSourceOutsideTheOpenFolderUsesItsOwnParentScope"] = SamePath(Current?.Session.Path, standaloneTarget)
            && Current!.Editor.CaretOffset > 0;
        var beforeExternal = Current;
        var external = NavigateDestinationAsync("https://example.invalid", Current!);
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Cancel");
        await external;
        checks["ExternalLinkStillRequiresDeliberateConfirmation"] = ReferenceEquals(Current, beforeExternal);
        checks["NavigationRetainsUndoIdentityDirtyBuffersAndSavedBytes"] = ReferenceEquals(targetDocument, target.Editor.Document)
            && target.Editor.CanUndo && source.Editor.CanUndo && target.Session.Text == targetSource && source.Session.Text == sourceText
            && await File.ReadAllTextAsync(targetPath) == savedTarget && await File.ReadAllTextAsync(sourcePath) == savedSource;
        return checks;
    }

    private async Task<TWindow> WaitForLinkDialogForReviewAsync<TWindow>(Func<TWindow, bool>? matches = null) where TWindow : Window
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (OwnedWindows.OfType<TWindow>().SingleOrDefault(window => matches?.Invoke(window) ?? true) is { } dialog) return dialog;
            await Task.Delay(100);
        }
        throw new IOException("Expected local-link choice dialog was not shown.");
    }

    private static void ClickLinkChoiceForReview(Window dialog, string label)
    {
        dialog.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
