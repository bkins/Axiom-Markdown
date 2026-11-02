using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task VerifyOwnedBatchRecycleForReviewAsync(string                    root
                                                           , string                    workspace
                                                           , EditorTab                 other
                                                           , IDictionary<string, bool> checks)
    {
        var prefix = "AxiomBatch-" + Guid.NewGuid().ToString("N");
        var paths = Enumerable.Range(1, 2).Select(index => Path.Combine(workspace, "RecycleProof", prefix + "-" + index + ".md")).ToArray();
        var backups = Path.Combine(root, "recycle-originals");
        Directory.CreateDirectory(backups);
        foreach (var path in paths)
        {
            await File.WriteAllTextAsync(path, "# Owned recycle fixture\n" + Path.GetFileName(path));
            File.Copy(path, Path.Combine(backups, Path.GetFileName(path)), overwrite: false);
        }
        var fixtures = paths.Select(path => new
        {
            Path   = path
          , Backup = Path.Combine(backups, Path.GetFileName(path))
          , Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
        }).ToArray();
        await File.WriteAllTextAsync(Path.Combine(root, "recycle-fixture.json"), JsonSerializer.Serialize(fixtures, new JsonSerializerOptions { WriteIndented = true }));
        await SetFolderAsync(workspace);
        foreach (var path in paths) await OpenAsync(path);
        await OpenAsync(other.Session.Path!);
        SelectFolderTargetsForReview(paths.Select(path => new MarkdownBatchTarget(Path.GetRelativePath(workspace, path), true)).ToArray());
        var recycle = _fileActionSource!.ExecuteAsync("workspace.batch.recycle");
        var dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Recycle");
        await AwaitBatchWithoutUnexpectedDialogForReviewAsync(recycle, root);
        checks["ConfirmedRecycleRemovesOnlyItsOwnedFilesAndCleanTabs"] = paths.All(path => !File.Exists(path))
            && Documents.All(tab => tab.Session.Path is not { } path || !paths.Contains(path, WorkspacePathBoundary.Comparer))
            && ReferenceEquals(Current, other) && other.Session.IsDirty && _folderFiles.IsEnabled;
        checks["RecycleKeepsTheUnrelatedDirtySourceFileUnchanged"] = await File.ReadAllTextAsync(other.Session.Path!) == "# A\n";
    }

    private async Task VerifyPartialBatchResultForReviewAsync(string workspace, string activePath, IDictionary<string, bool> checks)
    {
        var first = Path.Combine(workspace, "Partial", "P1.md");
        var second = Path.Combine(workspace, "Partial", "P2.md");
        await OpenAsync(first);
        var firstTab = Current!;
        var firstDocument = firstTab.Editor.Document;
        await OpenAsync(second);
        var secondTab = Current!;
        await OpenAsync(activePath);
        var targets = new[] { new MarkdownBatchTarget(Path.Combine("Partial", "P1.md"), true), new(Path.Combine("Partial", "P2.md"), true) };
        SelectFolderTargetsForReview(targets);
        var recentPath = Path.Combine(_paths.Root, "recent-documents.json");
        var originalRecent = await File.ReadAllBytesAsync(recentPath);
        try
        {
            // Force a metadata failure after the first physical move to verify an honest partial result.
            await File.WriteAllTextAsync(recentPath, "invalid fixture metadata{");
            var move = RunAsync(() => RunCapturedBatchAsync(MarkdownBatchOperation.Move, workspace, targets, "Target2"));
            var confirmation = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
            ClickLinkChoiceForReview(confirmation, "Move");
            var result = await WaitForLinkDialogForReviewAsync<ChoiceDialog>(window => window.Title == "Move batch stopped");
            var message = string.Join("\n", result.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
            checks["PartialResultNamesTheCompletedDestinationAndPendingSource"] = result.Title == "Move batch stopped"
                && message.Contains("Completed 1 of 2", StringComparison.Ordinal) && message.Contains("Target2", StringComparison.Ordinal)
                && message.Contains("P2.md", StringComparison.Ordinal);
            ClickLinkChoiceForReview(result, "OK");
            await move;
            checks["MetadataFailureKeepsTheMovedBufferAndLeavesTheNextFileInPlace"] = firstTab.Session.Path == Path.Combine(workspace, "Target2", "P1.md")
                && ReferenceEquals(firstDocument, firstTab.Editor.Document) && File.Exists(firstTab.Session.Path)
                && secondTab.Session.Path == second && File.Exists(second) && !File.Exists(Path.Combine(workspace, "Target2", "P2.md"))
                && _folderFiles.IsEnabled && firstTab.Editor.IsEnabled && secondTab.Editor.IsEnabled;
        }
        finally
        {
            await File.WriteAllBytesAsync(recentPath, originalRecent);
            RecentDocuments.Remove(first);
            if (File.Exists(Path.Combine(workspace, "Target2", "P1.md"))) RecentDocuments.Record(Path.Combine(workspace, "Target2", "P1.md"));
        }
    }

    private static async Task WriteBatchInvariantFilesForReviewAsync(string                              root
                                                                   , string                              workspace
                                                                   , IReadOnlyDictionary<string, string> saved)
    {
        var mappings = new Dictionary<string, string>
        {
            ["A.md"] = "A.md"
          , ["C.md"] = "C.md"
          , ["Target/B.md"] = "B.md"
          , ["Target/Folder/Child.md"] = "Folder/Child.md"
          , ["Target/Folder/Closed.md"] = "Folder/Closed.md"
          , ["Blocked/Folder/keep.txt"] = "Blocked/Folder/keep.txt"
          , ["Target2/P1.md"] = "Partial/P1.md"
          , ["Partial/P2.md"] = "Partial/P2.md"
        };
        var files = mappings.Select(entry => new
        {
            Path   = Path.Combine(workspace, entry.Key)
          , Sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saved[entry.Value])))
        }).ToArray();
        await File.WriteAllTextAsync(Path.Combine(root, "invariant-files.json"), JsonSerializer.Serialize(files, new JsonSerializerOptions { WriteIndented = true }));
    }
}
