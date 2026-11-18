using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFocusedViewsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Focused.md");
        var saved = "# Focused view\n\n" + string.Join("\n\n", Enumerable.Range(1, 90).Select(index => "## Heading " + index + "\n\nRetained paragraph " + index));
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nunsaved retained source\n");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        _preferences = _preferences with { ToolbarOnSide = true, CompactWorkbench = true, ShowFileNavigator = true, ShowOutline = true };
        _paneLayout = _paneLayout with { NavigatorWidth = 290, OutlineWidth = 270, EditorFraction = 0.63 };
        ApplyPreferences();
        PersistPaneLayout();
        var preferenceBytes = await File.ReadAllBytesAsync(Path.Combine(_paths.Root, "editor.json"));
        var layoutBytes = await File.ReadAllBytesAsync(Path.Combine(_paths.Root, "layout.json"));
        var previousWindow = WindowState;
        var previousView = (int)tab.ViewMode;
        checks["AllFocusedViewCommandsAreBacked"] = new[] { "fullscreen", "zen", "presentation", "standard" }
            .All(mode => _sharedCommands.Commands.Any(command => command.Id == "view.mode." + mode));
        tab.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F11 });
        await Task.Delay(200);
        checks["RoutedF11EntersFullscreenWithVisibleExit"] = WindowState == WindowState.FullScreen && _focusedViewBar.IsVisible && _commandBar.IsVisible;
        tab.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F11 });
        await Task.Delay(200);
        checks["SecondF11RestoresPreviousWindowState"] = WindowState == previousWindow && _focusedView == FocusedViewMode.Standard && !_focusedViewBar.IsVisible;
        await _sharedCommands.ExecuteAsync("view.mode.zen");
        UpdateLayout();
        checks["ZenFocusesSourceAndOmitsAllInactivePanes"] = _editorHost.IsVisible && !_preview.IsVisible && !_tabs.IsVisible
            && !_sidebar.IsVisible && !_outlineHost.IsVisible && !_sideCommandHost.IsVisible && !_commandBar.IsVisible
            && _focusedViewBar.ExitButton.IsVisible && !_focusedViewBar.PreviousButton.IsVisible && _workbench.ColumnDefinitions[4].ActualWidth == 0;
        checks["FocusedModesSuspendSplitSynchronization"] = CreatePreviewScrollContext() is null;
        tab.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Escape });
        await Task.Delay(100);
        checks["RoutedEscapeRestoresSideToolbarAndSplitRatio"] = _focusedView == FocusedViewMode.Standard && _tabs.IsVisible && _sideCommandHost.IsVisible
            && _sidebar.IsVisible && _outlineHost.IsVisible && _viewMode.SelectedIndex == previousView && SplitFractionForPaneReview() is > 0.62 and < 0.64;
        await _sharedCommands.ExecuteAsync("view.mode.presentation");
        checks["PresentationShowsOnlyPreviewAndSharedPageControls"] = _preview.IsVisible && !_editorHost.IsVisible && !_splitters[2].IsVisible
            && _focusedViewBar.PreviousButton.IsVisible && _focusedViewBar.NextButton.IsVisible && !_tabs.IsVisible;
        var ready = await PreviewConditionForReviewAsync(tab, "!!window.__axiomViewKeys");
        await _preview.InvokeScript("window.scrollTo(0,0); true");
        _focusedViewBar.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["NextPageMovesTheCurrentNativePreview"] = ready && await PreviewConditionForReviewAsync(tab, "window.scrollY > 10");
        await Task.Delay(500);
        _focusedViewBar.PreviousButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["PreviousPageReturnsTowardsTheTop"] = await PreviewConditionForReviewAsync(tab, "window.scrollY < 10");
        HandlePreviewViewRequest(new Uri("axiom-view://exit/foreign"));
        await Task.Delay(100);
        checks["ForeignPreviewTokenCannotExitTheFocusedView"] = _focusedView == FocusedViewMode.Presentation;
        await _preview.InvokeScript("window.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape',cancelable:true})); true");
        await Task.Delay(300);
        checks["NativePreviewEscapeBridgeRestoresThePriorView"] = _focusedView == FocusedViewMode.Standard && _viewMode.SelectedIndex == previousView;
        await _preview.InvokeScript("window.dispatchEvent(new KeyboardEvent('keydown',{key:'F11',cancelable:true})); true");
        await Task.Delay(300);
        checks["NativePreviewF11BridgeEntersFullscreen"] = _focusedView == FocusedViewMode.FullScreen && WindowState == WindowState.FullScreen;
        _focusedViewBar.ExitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await _sharedCommands.ExecuteAsync("view.mode.zen");
        await ShowHelpAsync("home");
        checks["HelpActionExitsFocusedViewAndExposesItsPane"] = _focusedView == FocusedViewMode.Standard && _helpHost.IsVisible;
        await _sharedCommands.ExecuteAsync("view.mode.zen");
        await _sharedCommands.ExecuteAsync("view.mode.presentation");
        await _sharedCommands.ExecuteAsync("view.mode.standard");
        checks["TransitionsRestoreThePreviouslyOpenHelpPane"] = _helpHost.IsVisible && _focusedView == FocusedViewMode.Standard && WindowState == previousWindow;
        var currentPreferences = await File.ReadAllBytesAsync(Path.Combine(_paths.Root, "editor.json"));
        var currentLayout = await File.ReadAllBytesAsync(Path.Combine(_paths.Root, "layout.json"));
        checks["TemporaryModesNeverRewritePaneOrEditorPreferences"] = preferenceBytes.SequenceEqual(currentPreferences) && layoutBytes.SequenceEqual(currentLayout);
        checks["SourceCaretSelectionDirtyUndoAndSavedBytesAreRetained"] = ReferenceEquals(Current, tab) && ReferenceEquals(document, tab.Editor.Document)
            && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo && tab.Editor.CaretOffset == caret
            && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4 && await File.ReadAllTextAsync(path) == saved;
        return checks;
    }
}
