using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyTabsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        await SetFolderAsync(root);
        var first = Current!;
        var saved = first.Session.Text;
        first.Editor.AppendText("\nretained dirty draft\n");
        first.Editor.Select(2, 3);
        var text = first.Session.Text;
        var caret = first.Editor.CaretOffset;
        var selectionStart = first.Editor.SelectionStart;
        var selectionLength = first.Editor.SelectionLength;
        var undo = first.Editor.CanUndo;
        for (var index = 0; index < 12; index++)
        {
            var path = Path.Combine(root, "Long Markdown document filename number " + index + ".md");
            await File.WriteAllTextAsync(path, "# Fixture " + index + "\n");
            await OpenAsync(path);
        }
        var active = Current!;
        await WaitForCurrentOperationAsync();
        MoveTab(first, _items.Count - 1);
        checks["TabReorderRetainsActiveAndEditorObjects"] = ReferenceEquals(Current, active) && ReferenceEquals(_items[^1], first)
                                                          && first.Session.Text == text && first.Session.IsDirty
                                                          && first.Editor.CaretOffset == caret && first.Editor.SelectionStart == selectionStart
                                                          && first.Editor.SelectionLength == selectionLength && first.Editor.CanUndo == undo;
        var remembered = _items.ToArray();
        var storedOrder = new TabOrderStore(_paths.Root).Load();
        checks["ExplicitTabOrderIsPersisted"] = storedOrder.Entries.Select(entry => entry.DraftKey)
            .SequenceEqual(remembered.Select(tab => tab.Session.DraftKey));
        _selectingTab = true;
        try
        {
            _items.Move(_items.IndexOf(first), 0);
            _tabs.SelectedItem = active;
        }
        finally
        {
            _selectingTab = false;
        }
        InitializeTabOrder();
        ApplyRememberedTabOrder();
        checks["ReloadedOrderRetainsActiveEditorAndBuffers"] = _items.SequenceEqual(remembered) && ReferenceEquals(Current, active)
                                                               && first.Session.Text == text && first.Editor.CanUndo == undo;
        var context = BuildTabContextMenu(first);
        context.Items.OfType<MenuItem>().Single(item => Equals(item.Tag, "document.close"))
               .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(100);
        var prompt = OwnedWindows.Single(window => window.Title == "Unsaved Markdown");
        prompt.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["InactiveDirtyTabClosePromptsAndCancelRetainsTarget"] = _items.Contains(first) && ReferenceEquals(Current, active)
                                                                       && first.Session.Text == text && first.Session.IsDirty;
        var files = BuildTabContextMenu(first).Items.OfType<MenuItem>().Single(item => Equals(item.Header, "File actions"));
        checks["DirtyTabMutationDisabledWithReason"] = files.Items.OfType<MenuItem>()
            .Where(item => item.Tag is string id && id.StartsWith("workspace.manage.", StringComparison.Ordinal))
            .All(item => !item.IsEnabled && ToolTip.GetTip(item)?.ToString()?.Contains("Save", StringComparison.Ordinal) == true);
        var clean = Documents.First(tab => !ReferenceEquals(tab, active) && !ReferenceEquals(tab, first) && tab.Session.Path is not null);
        var cleanPath = clean.Session.Path!;
        var cleanFiles = BuildTabContextMenu(clean).Items.OfType<MenuItem>().Single(item => Equals(item.Header, "File actions"));
        var rename = cleanFiles.Items.OfType<MenuItem>().Single(item => Equals(item.Tag, "workspace.manage.rename"));
        rename.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(100);
        var renameDialog = OwnedWindows.OfType<TextEntryDialog>().Single();
        var renameTarget = renameDialog.GetLogicalDescendants().OfType<TextBox>().Single().Text;
        renameDialog.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["CapturedTabRenameUsesTargetAndCancelRetainsFile"] = renameTarget == Path.GetFileName(cleanPath)
                                                                    && File.Exists(cleanPath) && ReferenceEquals(Current, active);
        var folder = _folder;
        var ownedCount = OwnedWindows.Count;
        try
        {
            _folder = null;
            rename.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            checks["StaleTabFileContextRejectsChangedFolder"] = OwnedWindows.Count == ownedCount && !rename.IsEnabled;
        }
        finally
        {
            _folder = folder;
        }
        clean.Header.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["SharedCloseButtonRetainsOtherActiveDocument"] = !_items.Contains(clean) && ReferenceEquals(Current, active) && first.Session.Text == text;
        rename.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        checks["ClosedTabContextCannotInvokeAnotherFileAction"] = OwnedWindows.Count == ownedCount && !rename.IsEnabled && File.Exists(cleanPath);
        _tabs.SelectedItem = first;
        _tabs.SelectedItem = active;
        Activate();
        await Task.Delay(50);
        var quickCycles = true;
        var cycleDiagnostics = new List<object>();
        for (var index = 0; index < 4; index++)
        {
            await PressTabCycleForReviewAsync(reverse: false, release: true);
            var expected = index % 2 == 0 ? first : active;
            cycleDiagnostics.Add(new
            {
                Step             = index
              , TargetMatches    = ReferenceEquals(Current, expected)
              , EditorMatches    = ReferenceEquals(_editorHost.Content, expected.Editor)
              , EditorHasFocus   = expected.Editor.IsKeyboardFocusWithin
              , WindowActive     = IsActive
              , FocusedControl   = FocusManager?.GetFocusedElement()?.GetType().FullName
            });
            quickCycles &= ReferenceEquals(Current, expected) && ReferenceEquals(_editorHost.Content, expected.Editor)
                           && expected.Editor.IsKeyboardFocusWithin;
        }
        checks["ControlTabReleaseTogglesRecentTabsAndFocus"] = quickCycles;
        await File.WriteAllTextAsync(Path.Combine(root, "cycle-diagnostic.json"), System.Text.Json.JsonSerializer.Serialize(cycleDiagnostics));
        _tabs.SelectedItem = first;
        _tabs.SelectedItem = active;
        var recentOther = Documents.Last(tab => !ReferenceEquals(tab, first) && !ReferenceEquals(tab, active));
        await PressTabCycleForReviewAsync(reverse: false, release: false);
        var heldCycles = ReferenceEquals(Current, first);
        await PressTabCycleForReviewAsync(reverse: false, release: false);
        heldCycles &= ReferenceEquals(Current, recentOther);
        await PressTabCycleForReviewAsync(reverse: true, release: true);
        checks["HeldControlUsesFrozenOrderAndReverse"] = heldCycles && ReferenceEquals(Current, first);
        await _sharedCommands.ExecuteAsync("navigation.previousTab");
        var previousSelected = ReferenceEquals(Current, active);
        await _sharedCommands.ExecuteAsync("navigation.nextTab");
        checks["NextPreviousCommandsRetainEditorSelectionAndUndo"] = previousSelected && ReferenceEquals(Current, first)
                                                                     && first.Editor.CaretOffset == caret && first.Editor.SelectionStart == selectionStart
                                                                     && first.Editor.SelectionLength == selectionLength && first.Editor.CanUndo == undo;
        UpdateLayout();
        _tabs.ScrollIntoView(first);
        await Task.Delay(100);
        UpdateLayout();
        var scrolling = _tabs.GetVisualDescendants().OfType<ScrollViewer>().Single();
        checks["OverflowScrollLeavesCloseAndEditorUsable"] = scrolling.Extent.Width > scrolling.Viewport.Width && scrolling.Offset.X > 0
                                                              && _tabs.Bounds.Height >= first.Header.Bounds.Height + 10
                                                              && first.Header.CloseButton.Bounds.Width >= 28 && _editorHost.Bounds.Height > 0;
        checks["TabActionsDoNotSaveOrReplaceDirtySource"] = await File.ReadAllTextAsync(first.Session.Path!) == saved
                                                             && first.Session.Text == text && first.Editor.CanUndo == undo;
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)ClientSize.Width, (int)ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(this);
            bitmap.Save(Path.Combine(root, "tabs-overflow.png"), PngBitmapEncoderOptions.Default);
        }
        return checks;
    }

    private async Task PressTabCycleForReviewAsync(bool reverse, bool release)
    {
        await WaitForCurrentOperationAsync();
        Current!.Editor.RaiseEvent(new KeyEventArgs
                                   {
                                       RoutedEvent  = KeyDownEvent
                                     , Key          = Key.Tab
                                     , KeyModifiers = KeyModifiers.Control | (reverse ? KeyModifiers.Shift : KeyModifiers.None)
                                   });
        await _tabCycleOperation;
        if (release)
        {
            RaiseEvent(new KeyEventArgs
                       {
                           RoutedEvent = KeyUpEvent
                         , Key         = Key.LeftCtrl
                       });
            await _tabCycleOperation;
        }
    }
}
