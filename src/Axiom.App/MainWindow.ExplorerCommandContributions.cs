using Avalonia.Input.Platform;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private IReadOnlyList<WorkbenchCommand> BuildExplorerCommands(WorkspaceTreeNode? node)
    {
        var commands = new List<WorkbenchCommand>();
        var capturedFolder = _folder;
        void Add(string commandId, string title, Func<Task> action)
        {
            commands.Add(new WorkbenchCommand(commandId, title, () => RunAsync(action), () =>
            {
                var available = capturedFolder is not null && string.Equals(capturedFolder, _folder, StringComparison.OrdinalIgnoreCase)
                                && Directory.Exists(capturedFolder) && !_busy && !_closing;
                if (available && node is not null)
                {
                    var path = Path.Combine(capturedFolder!, node.RelativePath);
                    available = node.IsDocument ? File.Exists(path) : Directory.Exists(path);
                }
                return new WorkbenchCommandAvailability(available, available ? null : "Open the same folder, confirm the target still exists and finish the current operation first.");
            }));
        }

        if (node is { IsDocument: true })
        {
            Add("workspace.openItem", "Open", () => OpenExplorerNodeAsync(node));
        }

        Add("workspace.createDocument", "New file…", () => CreateExplorerItemAsync(node, false));
        Add("workspace.manage.createfolder", "New folder…", () => CreateExplorerItemAsync(node, true));
        if (node is not null)
        {
            Add("workspace.manage.rename", "Rename…", () => RenameExplorerItemAsync(node));
            Add("workspace.manage.move", "Move…", () => ChooseExplorerMoveAsync(node));
            if (node.IsDocument)
            {
                Add("workspace.manage.duplicate", "Duplicate…", () => DuplicateExplorerDocumentAsync(node));
            }

            Add("workspace.manage.recycle", "Recycle…", () => RecycleExplorerItemAsync(node));
            Add("workspace.copyPath", "Copy path"
              , async () =>
            {
                if (Clipboard is { } clipboard)
                {
                    await clipboard.SetTextAsync(Path.Combine(_folder!, node.RelativePath));
                }
            });
            Add("workspace.showInExplorer", "Show in File Explorer", () => RevealExplorerItemAsync(node));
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
