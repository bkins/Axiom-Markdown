using Avalonia.Input.Platform;
using Axiom.Core;
using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private IReadOnlyList<WorkbenchCommand> BuildExplorerCommands(WorkspaceTreeNode? node)
    {
        var commands = new List<WorkbenchCommand>();
        var capturedFolder = _folder;
        void Add(string      commandId
               , string      title
               , Func<Task>  action
               , Func<bool>? additionalAvailability = null)
        {
            commands.Add(new WorkbenchCommand(commandId, title, () => RunAsync(action), () =>
            {
                var available = capturedFolder is not null && string.Equals(capturedFolder, _folder, StringComparison.OrdinalIgnoreCase)
                                && Directory.Exists(capturedFolder) && !_busy && !_closing && (additionalAvailability?.Invoke() ?? true);
                if (available && node is not null && commandId != WorkbenchWorkspacePinActions.ToggleCommandId)
                {
                    var path = Path.Combine(capturedFolder!, node.RelativePath);
                    available = node.IsDocument ? File.Exists(path) : Directory.Exists(path);
                }
                var reason = additionalAvailability?.Invoke() == false
                    ? "Copy a saved file or folder in Axiom first."
                    : "Open the same workspace, confirm the target still exists and finish the current operation first.";
                return new WorkbenchCommandAvailability(available, available ? null : reason);
            }));
        }

        if (node?.IsGroup == true)
        {
            return commands;
        }

        if (node is { IsDocument: true })
        {
            Add("workspace.openItem", "Open", () => OpenExplorerNodeAsync(node));
            Add(WorkbenchWorkspacePinActions.ToggleCommandId
              , WorkbenchWorkspacePinActions.GetToggleTitle(IsWorkspacePathPinned(node.RelativePath))
              , () => ToggleWorkspacePinAsync(node)
              , () => IsWorkspacePathPinned(node.RelativePath) || File.Exists(Path.Combine(capturedFolder!, node.RelativePath)));
        }

        Add("workspace.createDocument", "New file…", () => CreateExplorerItemAsync(node, false));
        Add("workspace.manage.createfolder", "New folder…", () => CreateExplorerItemAsync(node, true));
        if (node is null && OperatingSystem.IsWindows())
        {
            Add("workspace.showFolderInExplorer", "Show workspace in File Explorer", () => WorkbenchWindowsExplorer.ShowAsync(capturedFolder!));
        }
        Add(WorkbenchFileTransferActions.Paste.CommandId, WorkbenchFileTransferActions.Paste.Title
          , () => PasteSavedWorkspaceItemAsync(node), () => _copiedWorkspaceItem is not null);
        if (node is not null)
        {
            Add("workspace.manage.rename", "Rename…", () => RenameExplorerItemAsync(node));
            Add("workspace.manage.move", "Move…", () => ChooseExplorerMoveAsync(node));
            if (node.IsDocument)
            {
                Add("workspace.manage.duplicate", "Duplicate…", () => DuplicateExplorerDocumentAsync(node));
            }

            Add("workspace.manage.recycle", "Recycle…", () => RecycleExplorerItemAsync(node));
            Add(WorkbenchFileTransferActions.Copy.CommandId, WorkbenchFileTransferActions.Copy.Title, () => CopySavedWorkspaceItemAsync(node));
            Add(WorkbenchFileTransferActions.CopyPath.CommandId, WorkbenchFileTransferActions.CopyPath.Title
              , async () =>
            {
                if (Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(Path.Combine(_folder!, node.RelativePath));
                }
            });
            if (OperatingSystem.IsWindows()) Add(WorkbenchFileTransferActions.Reveal.CommandId, WorkbenchFileTransferActions.Reveal.Title, () => RevealExplorerItemAsync(node));
        }

        Add("workspace.refresh", "Refresh"
          , async () =>
        {
            if (_folder is { } root)
            {
                await SetFolderAsync(root);
            }
        });
        return commands;
    }
}
