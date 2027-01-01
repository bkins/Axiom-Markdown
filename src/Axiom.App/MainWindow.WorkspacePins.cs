using Avalonia.Controls;
using Axiom.Core;
using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private bool IsWorkspacePathPinned(string relativePath)
    {
        return _workspacePins.Any(pin => WorkspacePathBoundary.Comparer.Equals(pin.RelativePath, relativePath));
    }

    private async Task ToggleWorkspacePinAsync(WorkspaceTreeNode node)
    {
        if (_folder is not { } root || node.IsGroup || !node.IsDocument)
        {
            throw new IOException("Select a saved Markdown document in the open workspace.");
        }

        var path = Path.Combine(root, node.RelativePath);
        if (IsWorkspacePathPinned(node.RelativePath))
        {
            await _workspacePinService.UnpinAsync(root, path, _lifetime.Token);
        }
        else
        {
            if (!File.Exists(path))
            {
                throw new IOException("The selected workspace document no longer exists.");
            }

            await _workspacePinService.PinAsync(root, path, _lifetime.Token);
        }

        if (!SamePath(_folder, root))
        {
            return;
        }

        var pins = await _workspacePinService.GetPinsAsync(root, _lifetime.Token);
        if (!SamePath(_folder, root))
        {
            return;
        }

        _workspacePins = pins;
        FilterFolder();
        RefreshFeatureMenus();
    }

    internal Task ToggleWorkspacePinForTestingAsync(string relativePath)
    {
        return ToggleWorkspacePinAsync(new WorkspaceTreeNode(Path.GetFileName(relativePath), relativePath, true, []));
    }

    internal async Task<IReadOnlyDictionary<string, bool>> VerifyWorkspacePinsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var path = Path.Combine(workspace, "Pinned.md");
        var savedText = "# Saved pin target\n";
        await File.WriteAllTextAsync(path, savedText);
        var draft = Current!;
        draft.Editor.Text = "Unsaved draft stays active";
        await SetFolderAsync(workspace);

        var fileNode = _folderFiles.Items.OfType<WorkspaceTreeNode>().Single(node => node.RelativePath == "Pinned.md");
        var pinCommand = BuildExplorerCommands(fileNode).Single(command => command.Id == WorkbenchWorkspacePinActions.ToggleCommandId);
        var pinMenu = BuildExplorerContextMenu(fileNode);
        checks["PinAppearsForSavedMarkdownAndUsesSharedLabel"] = pinCommand.Availability().Enabled
            && pinMenu.Items.OfType<MenuItem>().Any(item => Equals(item.Header, "Pin"));
        await pinCommand.Execute();

        var pinnedGroup = _folderFiles.Items.OfType<WorkspaceTreeNode>().FirstOrDefault();
        var pinnedNode = pinnedGroup?.Children.SingleOrDefault();
        var unpinCommand = pinnedNode is null ? null : BuildExplorerCommands(pinnedNode).SingleOrDefault(command => command.Id == WorkbenchWorkspacePinActions.ToggleCommandId);
        checks["PinCreatesTopGroupAndDynamicUnpinAction"] = pinnedGroup is { IsGroup: true, Name: "Pinned" }
            && pinnedNode is { IsPinned: true, IsPinAlias: true }
            && unpinCommand?.Title == "Unpin";
        checks["PinDoesNotSwitchOrSaveActiveDraft"] = ReferenceEquals(Current, draft)
            && draft.Session.Text == "Unsaved draft stays active"
            && await File.ReadAllTextAsync(path) == savedText;

        await SetFolderAsync(workspace);
        checks["PinPersistsAcrossFolderRefresh"] = _folderFiles.Items.OfType<WorkspaceTreeNode>().FirstOrDefault() is { IsGroup: true, Name: "Pinned" };

        var otherWorkspace = Path.Combine(root, "other-workspace");
        Directory.CreateDirectory(otherWorkspace);
        await SetFolderAsync(otherWorkspace);
        checks["PinsStayScopedToTheirWorkspace"] = !_folderFiles.Items.OfType<WorkspaceTreeNode>().Any(node => node.IsGroup);

        await SetFolderAsync(workspace);
        File.Delete(path);
        await SetFolderAsync(workspace);
        var staleAlias = _folderFiles.Items.OfType<WorkspaceTreeNode>().First().Children.Single();
        var staleUnpin = BuildExplorerCommands(staleAlias).Single(command => command.Id == WorkbenchWorkspacePinActions.ToggleCommandId);
        checks["MissingPinnedFileCanStillBeUnpinned"] = staleUnpin.Availability().Enabled;
        await staleUnpin.Execute();
        checks["UnpinRemovesStaleEntry"] = !_folderFiles.Items.OfType<WorkspaceTreeNode>().Any(node => node.IsGroup)
            && (await _workspacePinService.GetPinsAsync(workspace)).Count == 0;
        return checks;
    }
}
