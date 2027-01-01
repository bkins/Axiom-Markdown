using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyToolRailForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Tools.md");
        const string saved = "# Tools\n\n## Second heading\n\nRetained source\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nretained unsaved source");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        checks["MarkdownRailContainsOnlyFourRegisteredBackedActions"] = _toolRail.Buttons.Select(button => button.Tag?.ToString())
            .SequenceEqual(new[] { "outline", "search", "help", "reset" });
        _toolRail.Buttons.Single(button => Equals(button.Tag, "outline")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["OutlineActionOpensItsActualPanel"] = _outlineHost.IsVisible && _preferences.ShowOutline;
        _toolRail.Buttons.Single(button => Equals(button.Tag, "search")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        checks["SearchActionReplacesOutlineAndFocusesTheQuery"] = _contentSearchHost.IsVisible && !_outlineHost.IsVisible && _contentSearch.Query.IsKeyboardFocusWithin;
        _toolRail.Buttons.Single(button => Equals(button.Tag, "help")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        checks["HelpActionExposesOfflineHelpWithoutAnEmptyModule"] = _helpHost.IsVisible && _helpPanel is not null && !_contentSearchHost.IsVisible;
        _busy = true;
        try
        {
            _toolRail.Refresh();
            var shown = _helpHost.IsVisible;
            _toolRail.Buttons.Single(button => Equals(button.Tag, "outline")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            checks["BusyAvailabilityDisablesAndRechecksRailActions"] = _toolRail.Buttons.All(button => !button.IsEnabled) && shown && _helpHost.IsVisible;
        }
        finally
        {
            _busy = false;
            _toolRail.Refresh();
        }
        _toolRail.Height = 85;
        UpdateLayout();
        var last = _toolRail.Buttons.Last();
        last.Focus();
        last.BringIntoView();
        await Task.Delay(100);
        var viewer = (ScrollViewer)_toolRail.Child!;
        var position = last.TranslatePoint(default, viewer);
        checks["KeyboardCanReachTheLastToolInAShortRail"] = last.IsKeyboardFocusWithin && viewer.Offset.Y > 0 && position is { } point
            && point.Y >= -1 && point.Y + last.Bounds.Height <= viewer.Bounds.Height + 1;
        checks["ScrollableRailRetainsMinimumControlHitTargets"] = _toolRail.Buttons.All(button => button.Bounds.Width >= 30 && button.Bounds.Height >= 30);
        _toolRail.Height = double.NaN;
        _toolRail.SetActions([]);
        ApplyShellLayout();
        UpdateLayout();
        checks["NoRegisteredPanelsLeaveNoRailOrReservedColumn"] = !_toolRail.IsVisible && _workbench.ColumnDefinitions[5].ActualWidth == 0;
        InitializeToolRail();
        ApplyShellLayout();
        UpdateLayout();
        checks["RegisteringBackedToolsRestoresTheRailAndColumn"] = _toolRail.IsVisible && _toolRail.Buttons.Count == 4 && _workbench.ColumnDefinitions[5].ActualWidth == 44;
        _toolRail.Buttons.Last().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["RegisteredResetRestoresDefaultPanesWithoutChangingEditorMode"] = !_helpHost.IsVisible && !_contentSearchShown && _paneLayout.EditorFraction == 0.5
            && _viewMode.SelectedIndex == (int)tab.ViewMode;
        await _sharedCommands.ExecuteAsync("view.mode.zen");
        checks["FocusedViewTemporarilySuppressesRegisteredTools"] = !_toolRail.IsVisible;
        await _sharedCommands.ExecuteAsync("view.mode.standard");
        checks["ExitingFocusedViewRestoresTheRegisteredTools"] = _toolRail.IsVisible && _toolRail.Buttons.Count == 4;
        checks["ToolActionsRetainSourceCaretSelectionDirtyUndoAndSavedBytes"] = ReferenceEquals(Current, tab) && ReferenceEquals(document, tab.Editor.Document)
            && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo && tab.Editor.CaretOffset == caret
            && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4 && await File.ReadAllTextAsync(path) == saved;
        return checks;
    }
}
