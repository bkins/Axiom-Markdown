using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFolderOutlineForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var path = Path.Combine(workspace, "Note.md");
        const string saved = "# Parent\n## Child\n### Third\n#### Fourth\n##### Fifth\n###### Sixth\n### Duplicate\n### Duplicate\n# Last\n```md\n# Fenced example\n```\n";
        await File.WriteAllTextAsync(path, saved);
        await File.WriteAllTextAsync(Path.Combine(workspace, "Closed.md"), "# Closed source\n");
        await SetFolderAsync(workspace);
        checks["FilesStartWithLazyPlaceholdersInsteadOfEagerWorkspaceParsing"] = _folderOutlineDocuments.Values.All(node => !node.IsExpanded
            && node.Children is [{ IsPlaceholder: true }]);
        _folderFilter.Text = "Note";
        await Task.Delay(50);
        checks["FilenameFilteringDoesNotEagerlyExpandDocumentOutlines"] = _folderOutlineDocuments.Values.All(node => !node.IsExpanded
            && node.Children is [{ IsPlaceholder: true }]);
        _folderFilter.Text = "";
        await Task.Delay(50);
        UpdateLayout();
        var document = _folderOutlineDocuments["Note.md"];
        document.IsExpanded = true;
        await WaitForFolderOutlineForReviewAsync(document);
        var headings = EnumerateFolderNodes(document.Children).Where(node => node.Heading is not null).ToArray();
        checks["ActualExpansionLoadsH1ThroughH6AndExcludesFencedExamples"] = Enumerable.Range(1, 6).All(level => headings.Any(node => node.Heading!.Level == level))
            && headings.All(node => node.Name != "Fenced example") && document.Children.Count == 2;
        checks["HeadingHierarchyUsesActualNestedTreeNodes"] = document.Children[0].Name == "Parent"
            && document.Children[0].Children[0].Name == "Child"
            && document.Children[0].Children[0].Children[0].Children[0].Children[0].Children[0].Name == "Sixth";
        checks["LoadingAnOutlineDoesNotOpenOrDirtyItsSavedDocument"] = Documents.All(tab => tab.Session.Path != path)
            && await File.ReadAllTextAsync(path) == saved;
        _folderFiles.SelectedItem = document;
        await OpenSelectedFolderDocumentAsync();
        checks["OpeningAWorkspaceFileFromItsSelectedRowOpensTheDocument"] = Current is { } selectedTab
            && SamePath(selectedTab.Session.Path, path) && selectedTab.Session.Text == saved;
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nworking source edit\n");
        var text = tab.Session.Text;
        var editorDocument = tab.Editor.Document;
        await LoadFolderOutlineAsync(document);
        var oldChild = FolderHeadingForReview(document, "Child");
        var target = FolderHeadingForReview(document, "Sixth");
        _folderFiles.SelectedItem = target;
        _folderFiles.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Enter });
        for (var attempt = 0; attempt < 100 && tab.Editor.CaretOffset != target.Heading!.Source.Offset; attempt++) await Task.Delay(25);
        checks["RoutedEnterNavigatesTheActualHeadingWithoutChangingSource"] = tab.Editor.CaretOffset == target.Heading!.Source.Offset
            && ReferenceEquals(editorDocument, tab.Editor.Document) && tab.Session.Text == text && tab.Session.IsDirty && tab.Editor.CanUndo;
        _folderFiles.SelectedItem = FolderHeadingForReview(document, "Child");
        RefreshFolderSelection();
        var context = BuildExplorerContextMenu((WorkspaceTreeNode)_folderFiles.SelectedItem!);
        checks["HeadingsAreExcludedFromFileBatchTargetsAndContextUsesTheirDocument"] = SelectedFolderItems().Length == 0
            && CaptureFolderSelection().Length == 0 && !_sharedCommands.Find("workspace.batch.move")!.Availability().Enabled
            && context.Items.OfType<MenuItem>().Any(item => WorkbenchCommandPresenter.GetCommandId(item) == "workspace.openItem")
            && document.Children.All(node => !node.IsFolder && !node.IsFileSystemItem);
        tab.Editor.Document.Insert(0, "Inserted prefix\n");
        var changed = tab.Session.Text;
        await OpenFolderTreeNodeAsync(oldChild);
        checks["AStaleUniqueHeadingRebasesToItsCurrentUnsavedSource"] = tab.Editor.CaretOffset == changed.IndexOf("## Child", StringComparison.Ordinal)
            && tab.Session.Text == changed;
        var staleDuplicate = FolderHeadingForReview(document, "Duplicate");
        tab.Editor.AppendText("\n### Duplicate\n");
        var ambiguous = tab.Session.Text;
        tab.Editor.CaretOffset = 2;
        await OpenFolderTreeNodeAsync(staleDuplicate);
        checks["ChangedDuplicateHeadingsNeverReuseAnOldOffset"] = tab.Editor.CaretOffset == 2 && tab.Session.Text == ambiguous
            && _status.Text?.Contains("ambiguous", StringComparison.Ordinal) == true;
        FolderHeadingForReview(document, "Parent").IsExpanded = false;
        RenderPreview();
        checks["LiveOutlineRefreshRetainsCollapsedHeadingChoices"] = !FolderHeadingForReview(document, "Parent").IsExpanded;
        await SetFolderAsync(workspace);
        document = _folderOutlineDocuments["Note.md"];
        await WaitForFolderOutlineForReviewAsync(document);
        checks["WorkspaceRefreshRestoresDocumentAndHeadingExpansion"] = document.IsExpanded && !FolderHeadingForReview(document, "Parent").IsExpanded;
        tab.Editor.Undo();
        checks["HeadingNavigationPreservesUndoAndOriginalSavedBytes"] = tab.Session.Text == changed
            && ReferenceEquals(tab.Editor.Document, editorDocument) && await File.ReadAllTextAsync(path) == saved;
        var alternate = Path.Combine(root, "alternate");
        Directory.CreateDirectory(alternate);
        await File.WriteAllTextAsync(Path.Combine(alternate, "Note.md"), "# Alternate\n");
        var staleDocument = _folderOutlineDocuments["Closed.md"];
        await _folderOutlineReadGate.WaitAsync();
        Task lateLoad;
        try
        {
            lateLoad = LoadFolderOutlineAsync(staleDocument);
            await SetFolderAsync(alternate);
        }
        finally
        {
            _folderOutlineReadGate.Release();
        }
        await lateLoad;
        checks["LateOutlineReadsCannotPopulateAReplacementWorkspace"] = _folderOutlineDocuments.Count == 1
            && _folderOutlineDocuments["Note.md"].Children is [{ IsPlaceholder: true }]
            && staleDocument.Children is [{ IsPlaceholder: true }] && _folderHeadingExpansion.Count == 0;
        checks["WorkspaceChangesRetainTheUnrelatedWorkingDocument"] = Documents.Contains(tab) && tab.Session.IsDirty
            && tab.Session.Text == changed && ReferenceEquals(tab.Editor.Document, editorDocument);
        await File.WriteAllTextAsync(Path.Combine(root, "invariant-files.json"), JsonSerializer.Serialize(new[]
        {
            new { Path = path, Sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saved))) }
        }));
        return checks;
    }

    private static WorkspaceTreeNode FolderHeadingForReview(WorkspaceTreeNode document, string text)
    {
        return EnumerateFolderNodes(document.Children).First(node => node.Heading is not null && node.Name == text);
    }

    private static async Task WaitForFolderOutlineForReviewAsync(WorkspaceTreeNode document)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (document.Children.Any(node => node.Heading is not null)) return;
            await Task.Delay(25);
        }
        throw new IOException("Lazy headings did not load: " + document.Name + "; expanded=" + document.IsExpanded + "; children=" + string.Join(", ", document.Children.Select(node => node.Name)));
    }
}
