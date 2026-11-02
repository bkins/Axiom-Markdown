using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private MarkdownClipboardSnapshot? _copiedWorkspaceItem;

    private async Task CopySavedWorkspaceItemAsync(WorkspaceTreeNode node)
    {
        var root = _folder ?? throw new IOException("Open a workspace folder first.");
        var captured = await new MarkdownSavedClipboard(_paths.Root).CaptureAsync(root, node.RelativePath);
        _copiedWorkspaceItem = captured;
        _status.Text = "Copied saved content: " + captured.Name + ". Unsaved edits are not included; Copy path is separate.";
        RefreshFeatureMenus();
    }

    private async Task PasteSavedWorkspaceItemAsync(WorkspaceTreeNode? node)
    {
        var root = _folder ?? throw new IOException("Open a workspace folder first.");
        var snapshot = _copiedWorkspaceItem ?? throw new IOException("Copy a saved file or folder in Axiom first.");
        var folder = node is null ? "" : node.IsDocument ? Path.GetDirectoryName(node.RelativePath) ?? "" : node.RelativePath;
        var relative = await TextEntryDialog.ShowAsync(this
                                                     , "Paste saved item"
                                                     , "Choose a new location in this workspace. Existing files and folders are never replaced."
                                                     , Path.Combine(folder, snapshot.Name));
        if (relative is null) return;
        var service = new MarkdownSavedClipboard(_paths.Root);
        var destination = service.ReviewDestination(root, relative, snapshot);
        var detail = "Create: " + destination + "\n" + snapshot.FileCount + " files; " + snapshot.DirectoryCount + " nested folders; " + snapshot.TotalBytes
            + " saved bytes.\nCopied Markdown identities get fresh IDs. Links remain as written, including identity links that may still point to originals; unsaved edits are not copied.";
        if (await ChoiceDialog.ShowAsync(this, "Paste saved snapshot?", detail, "Paste", "Cancel") != "Paste") return;
        if (!SamePath(root, _folder)) throw new IOException("The workspace changed. Nothing was pasted.");
        await service.PasteAsync(root, relative, snapshot);
        await SetFolderAsync(root);
        _status.Text = "Pasted saved snapshot at " + relative + ". Original files and working buffers retained.";
    }
}
