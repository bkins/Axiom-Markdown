using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFileNavigationForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        var nested = Path.Combine(workspace, "Nested");
        Directory.CreateDirectory(nested);
        var firstPath = Path.Combine(nested, "First.md");
        var otherPath = Path.Combine(workspace, "Other.md");
        await File.WriteAllTextAsync(firstPath, "# First\n");
        await File.WriteAllTextAsync(otherPath, "# Other\n");
        await SetFolderAsync(workspace);
        await OpenAsync(firstPath);
        var first = Current!;
        first.Editor.AppendText("retained dirty source");
        first.Editor.Select(2, 3);
        var source = first.Session.Text;
        var caret = first.Editor.CaretOffset;
        var selection = first.Editor.SelectionLength;
        var undo = first.Editor.CanUndo;
        await Task.Delay(100);
        var branch = _folderFiles.Items.OfType<WorkspaceTreeNode>().Single(node => node.Name == "Nested");
        checks["OpenExpandsAncestorsAndSelectsActiveFileWithoutStealingFocus"] = branch.IsExpanded
            && _folderFiles.GetVisualDescendants().OfType<TreeViewItem>().Any(item => ReferenceEquals(item.DataContext, branch) && item.IsExpanded)
            && _folderFiles.SelectedItem is WorkspaceTreeNode selected && selected.RelativePath == Path.GetRelativePath(workspace, firstPath)
            && first.Editor.TextArea.IsKeyboardFocusWithin;
        first.Editor.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent  = KeyDownEvent
          , Key          = Key.L
          , KeyModifiers = KeyModifiers.Control | KeyModifiers.Shift
        });
        await WaitForCurrentOperationAsync();
        checks["VisibilityShortcutShowsFilterAndFocusesQuery"] = _folderFilterPanel.IsVisible && _folderFilter.IsKeyboardFocusWithin;
        _folderFilter.Text = "FIRST";
        await Task.Delay(100);
        checks["FilenameFilterKeepsMatchingAncestorAndActivePath"] = _folderFiles.Items.OfType<WorkspaceTreeNode>().Single().Name == "Nested"
            && _folderFiles.SelectedItem is WorkspaceTreeNode match && match.Name == "First.md";
        var escape = new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Escape };
        _folderFilter.RaiseEvent(escape);
        await File.WriteAllTextAsync(Path.Combine(root, "escape-focus.txt"), $"Visible={_folderFilterPanel.IsVisible}; Query={_folderFilter.Text}; Status={_folderFilterStatus.IsVisible}; NavigatorFocused={_folderFiles.IsKeyboardFocusWithin}; QueryFocused={_folderFilter.IsKeyboardFocusWithin}; Handled={escape.Handled}; Focus={FocusManager?.GetFocusedElement()?.GetType().FullName}");
        checks["EscapeHidesWithoutClearingQueryAndReturnsNavigatorFocus"] = !_folderFilterPanel.IsVisible && _folderFilter.Text == "FIRST"
            && _folderFilterStatus.IsVisible && _folderFiles.IsKeyboardFocusWithin;
        await _sharedCommands.ExecuteAsync("folder.filter");
        _folderFilter.Text = "Other";
        await Task.Delay(100);
        checks["HiddenActiveFileIsExplainedWithoutClearingFilterOrChangingTab"] = _folderFilterStatus.Text!.Contains("hidden by filter", StringComparison.Ordinal)
            && _folderFilter.Text == "Other" && ReferenceEquals(Current, first);
        _folderFilterPanel.GetLogicalDescendants().OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(100);
        checks["ExplicitClearRestoresActiveSelectionAndRetainsQueryFocus"] = _folderFilter.Text == "" && !_folderFilterStatus.IsVisible
            && _folderFiles.SelectedItem is WorkspaceTreeNode restored && restored.Name == "First.md" && _folderFilter.IsKeyboardFocusWithin;
        FileFilter.Hide();
        first.Editor.TextArea.Focus();
        await File.WriteAllTextAsync(Path.Combine(workspace, "Added.md"), "# Added\n");
        first.Editor.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F5 });
        await WaitForCurrentOperationAsync();
        await Task.Delay(100);
        checks["F5RefreshListsNewFileAndRevealsActivePathWithoutFocusChange"] = _folderFiles.Items.OfType<WorkspaceTreeNode>().Any(node => node.Name == "Added.md")
            && _folderFiles.SelectedItem is WorkspaceTreeNode refreshed && refreshed.Name == "First.md" && first.Editor.TextArea.IsKeyboardFocusWithin;
        await OpenAsync(otherPath);
        _tabs.SelectedItem = first;
        await Task.Delay(100);
        checks["TabActivationReconcilesFileTreeAndRetainsEditorState"] = _folderFiles.SelectedItem is WorkspaceTreeNode active && active.Name == "First.md"
            && first.Session.Text == source && first.Editor.CaretOffset == caret && first.Editor.SelectionLength == selection
            && first.Editor.CanUndo == undo && first.Editor.TextArea.IsKeyboardFocusWithin;
        checks["NavigationDoesNotSaveDirtyMarkdown"] = await File.ReadAllTextAsync(firstPath) == "# First\n" && first.Session.IsDirty;
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)ClientSize.Width, (int)ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(this);
            bitmap.Save(Path.Combine(root, "file-navigation.png"), PngBitmapEncoderOptions.Default);
        }
        return checks;
    }
}
