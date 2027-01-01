using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFileTransferForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        var folder = Path.Combine(workspace, "Folder, source");
        Directory.CreateDirectory(Path.Combine(folder, "empty"));
        var path = Path.Combine(folder, "file with spaces, comma.md");
        var identity = Guid.NewGuid();
        var saved = "\uFEFF<!-- axiom:documentId=" + identity + " -->\r\n# Saved\r\n[asset](asset.bin)\r\n";
        await File.WriteAllBytesAsync(path, Encoding.UTF8.GetBytes(saved));
        await File.WriteAllBytesAsync(Path.Combine(folder, "asset.bin"), [255, 0, 42]);
        await SetFolderAsync(workspace);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("unsaved source edit");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selectedFolder = new WorkspaceTreeNode("Folder, source", "Folder, source", false, []);
        var commands = BuildExplorerCommands(selectedFolder);
        var contributions = new WorkbenchCommandSource(id => commands.FirstOrDefault(command => command.Id == id));
        checks["PasteIsVisibleButUnavailableUntilAnInAppSnapshotExists"] = contributions.Find("workspace.pasteFile") is not null
            && !contributions.Find("workspace.pasteFile")!.Availability().Enabled;
        checks["CopySavedItemAndCopyPathAreDistinctBackedActions"] = contributions.Find("workspace.copyFile")?.Title == WorkbenchFileTransferActions.Copy.Title
            && contributions.Find("workspace.copyPath")?.Title == WorkbenchFileTransferActions.CopyPath.Title;
        await contributions.ExecuteAsync("workspace.copyFile");
        checks["CopyCapturesSavedFolderContentsDespiteAnUnrelatedWorkingEdit"] = _copiedWorkspaceItem is { FileCount: 2, DirectoryCount: 1 }
            && contributions.Find("workspace.pasteFile")!.Availability().Enabled;
        var paste = contributions.ExecuteAsync("workspace.pasteFile");
        var name = await WaitForLinkDialogForReviewAsync<TextEntryDialog>();
        ClickLinkChoiceForReview(name, "Cancel");
        await paste;
        checks["CancelingTheDestinationPromptDoesNotCreateACopy"] = Directory.GetDirectories(workspace).Length == 1;
        paste = contributions.ExecuteAsync("workspace.pasteFile");
        name = await WaitForLinkDialogForReviewAsync<TextEntryDialog>();
        name.GetLogicalDescendants().OfType<TextBox>().Single().Text = "Canceled, copy";
        ClickLinkChoiceForReview(name, "Continue");
        var confirmation = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(confirmation, "Cancel");
        await paste;
        checks["CancelingReviewedPasteLeavesNoDestinationOrTemporaryFiles"] = !Directory.Exists(Path.Combine(workspace, "Canceled, copy"))
            && Directory.GetFileSystemEntries(workspace, ".axiom-copy-*").Length == 0;
        paste = contributions.ExecuteAsync("workspace.pasteFile");
        name = await WaitForLinkDialogForReviewAsync<TextEntryDialog>();
        name.GetLogicalDescendants().OfType<TextBox>().Single().Text = "Copied, folder";
        ClickLinkChoiceForReview(name, "Continue");
        confirmation = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(confirmation, "Paste");
        await paste;
        var copiedPath = Path.Combine(workspace, "Copied, folder", Path.GetFileName(path));
        var copiedText = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(copiedPath));
        checks["ConfirmedFolderPasteUsesSavedContentWithFreshIdentityAndOriginalFormatting"] = DocumentIdCodec.Find(copiedText) != identity
            && DocumentIdCodec.Reassign(copiedText, identity) == saved && Directory.Exists(Path.Combine(workspace, "Copied, folder", "empty"))
            && (await File.ReadAllBytesAsync(Path.Combine(workspace, "Copied, folder", "asset.bin"))).SequenceEqual(new byte[] { 255, 0, 42 });
        checks["CopyAndPasteRetainTheOpenDirtyDocumentCaretSelectionUndoAndSavedSource"] = ReferenceEquals(Current, tab)
            && ReferenceEquals(tab.Editor.Document, document) && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo
            && tab.Editor.CaretOffset == caret && tab.Editor.SelectionLength == 4 && Encoding.UTF8.GetString(await File.ReadAllBytesAsync(path)) == saved;
        var fileNode = new WorkspaceTreeNode(Path.GetFileName(path), Path.GetRelativePath(workspace, path), true, []);
        foreach (var node in new WorkspaceTreeNode?[] { fileNode, selectedFolder, null })
        {
            var revealCommands = BuildExplorerCommands(node);
            var id = node is null ? "workspace.showFolderInExplorer" : "workspace.showInExplorer";
            var revealSource = new WorkbenchCommandSource(commandId => revealCommands.FirstOrDefault(command => command.Id == commandId));
            var requested = node is null ? workspace : Path.Combine(workspace, node.RelativePath);
            checks["ActualExplorerSelects" + (node is null ? "Workspace" : node.IsDocument ? "FileWithSpacesAndComma" : "FolderWithComma")] =
                await ExplorerSelectionReview.ExecuteAndVerifyAsync(requested, async () =>
                {
                    for (var attempt = 0; attempt < 50 && _busy; attempt++) await Task.Delay(25);
                    if (!await revealSource.ExecuteAsync(id)) throw new IOException("Explorer action unavailable: " + id + "; " + revealSource.Find(id)?.Availability().Reason);
                });
        }
        var expected = new[] { path, copiedPath, Path.Combine(workspace, "Copied, folder", "asset.bin") }.Select(file => new
        {
            Path   = file
          , Sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)))
        });
        await File.WriteAllTextAsync(Path.Combine(root, "invariant-files.json"), JsonSerializer.Serialize(expected));
        return checks;
    }
}
