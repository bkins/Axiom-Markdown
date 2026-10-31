using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private Control? _keyboardContextTarget;
    private ContextMenu? _keyboardContextMenu;
    private void OnContextMenuKeyUp(object?      sender
                                  , KeyEventArgs eventArgs)
    {
        if (eventArgs.Key is not Key.F10 and not Key.Apps || _keyboardContextTarget is not { } target)
        {
            return;
        }

        _keyboardContextTarget = null;
        eventArgs.Handled      = true;
        var menu = ReferenceEquals(target, _folderFiles) ? BuildExplorerContextMenu(_folderFiles.SelectedItem as WorkspaceTreeNode) : ReferenceEquals(target
                                                                                                                                                    , Current?.Editor) ? BuildEditorContextMenu(Current!.Editor) : null;
        if (menu is null)
        {
            return;
        }

        _keyboardContextMenu?.Close();
        _keyboardContextMenu = menu;
        menu.Closed += (_, _) =>
        {
            if (ReferenceEquals(_keyboardContextMenu, menu))
            {
                _keyboardContextMenu = null;
            }
        };
        menu.Open(target);
    }

    private MenuItem ContextAction(string                                  commandId
                                 , string                                  label
                                 , Func<Task>                              action
                                 , Func<WorkbenchCommandAvailability>       availability)
    {
        var source = new WorkbenchCommandSource(id => id == commandId
            ? new WorkbenchCommand(commandId, label, () => RunAsync(action), availability)
            : null);
        return new WorkbenchCommandPresenter(source).CreateMenuItem(commandId)!;
    }

    private void WireEditorContextMenu(EditorTab tab)
    {
        tab.Editor.ContextRequested += (_, eventArgs) =>
        {
            var editor = tab.Editor;
            if (eventArgs.TryGetPosition(editor.TextArea.TextView, out var point) && editor.TextArea.TextView.GetPosition(point + editor.TextArea.TextView.ScrollOffset) is { } position)
            {
                var offset = editor.Document.GetOffset(position.Line, position.Column);
                if (offset < editor.SelectionStart || offset > editor.SelectionStart + editor.SelectionLength)
                {
                    editor.Select(offset, 0);
                }
            }

            _tabs.SelectedItem = tab.Item;
            BuildEditorContextMenu(editor).Open(editor);
            eventArgs.Handled = true;
        };
    }

    private ContextMenu BuildEditorContextMenu(TextEditor editor)
    {
        var menu = new ContextMenu();
        var presenter = new WorkbenchCommandPresenter(_sharedCommands);
        menu.Items.Add(presenter.CreateMenuItem("editor.undo", "Undo")!);
        menu.Items.Add(presenter.CreateMenuItem("editor.redo", "Redo")!);
        menu.Items.Add(new Separator());
        foreach (var commandId in new[] { "editor.cut", "editor.copy", "editor.paste", "editor.selectAll" })
        {
            menu.Items.Add(presenter.CreateMenuItem(commandId)!);
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(presenter.CreateMenuItem("editor.find", "Find and replace…")!);
        var formatting = new MenuItem { Header = "Format" };
        foreach (var contribution in WorkbenchMarkdownActions.All)
        {
            var item = presenter.CreateMenuItem(contribution.CommandId, contribution.Title);
            if (item is not null)
            {
                formatting.Items.Add(item);
            }
        }
        menu.Items.Add(formatting);
        return menu;
    }

    private static TreeViewItem? ExplorerItem(object? source)
    {
        return source is Control control ? control as TreeViewItem ?? control.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
    }

    private void ShowExplorerContextMenu(object?                   sender
                                       , ContextRequestedEventArgs eventArgs)
    {
        var item = ExplorerItem(eventArgs.Source);
        var node = item?.DataContext as WorkspaceTreeNode;
        if (node is not null)
        {
            _folderFiles.SelectedItem = node;
        }

        BuildExplorerContextMenu(node).Open(item ?? (Control)_folderFiles);
        eventArgs.Handled = true;
    }

    private ContextMenu BuildExplorerContextMenu(WorkspaceTreeNode? node)
    {
        var menu = new ContextMenu();
        var capturedFolder = _folder;
        void Add(string commandId, string title, Func<Task> action)
        {
            menu.Items.Add(ContextAction(commandId, title, action, () =>
            {
                var available = capturedFolder is not null && string.Equals(capturedFolder, _folder, StringComparison.OrdinalIgnoreCase)
                                && !_busy && !_closing;
                return new WorkbenchCommandAvailability(available, available ? null : "Open the same folder and finish the current operation first.");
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
            menu.Items.Add(new Separator());
            Add("workspace.manage.rename", "Rename…", () => RenameExplorerItemAsync(node));
            Add("workspace.manage.move", "Move…", () => ChooseExplorerMoveAsync(node));
            if (node.IsDocument)
            {
                Add("workspace.manage.duplicate", "Duplicate…", () => DuplicateExplorerDocumentAsync(node));
            }

            Add("workspace.manage.recycle", "Recycle…", () => RecycleExplorerItemAsync(node));
            menu.Items.Add(new Separator());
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
        return menu;
    }
}
