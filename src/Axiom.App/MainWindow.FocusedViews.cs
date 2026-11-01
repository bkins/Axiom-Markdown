using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchViewBar _focusedViewBar = new();
    private FocusedViewMode _focusedView;
    private WindowState _previousWindowState;
    private double _focusedHorizontalOffset;
    private double _focusedVerticalOffset;
    private EditorTab? _focusedTab;
    private bool _focusedHelpVisible;

    private void InitializeFocusedViews()
    {
        _focusedViewBar.ExitButton.Click += (_, _) => ExitFocusedView();
        _focusedViewBar.PreviousButton.Click += async (_, _) => await MovePresentationPageAsync(-0.85);
        _focusedViewBar.NextButton.Click += async (_, _) => await MovePresentationPageAsync(0.85);
    }

    private Task SetFocusedViewAsync(FocusedViewMode mode)
    {
        var toggleOff = mode == FocusedViewMode.FullScreen && _focusedView == mode;
        ExitFocusedView();
        if (toggleOff || mode == FocusedViewMode.Standard) return Task.CompletedTask;
        _previousWindowState = WindowState;
        _focusedTab = Current;
        _focusedHelpVisible = _helpHost.IsVisible;
        _focusedHorizontalOffset = Current?.Editor.HorizontalOffset ?? 0;
        _focusedVerticalOffset = Current?.Editor.VerticalOffset ?? 0;
        _previewScrollSynchronization.Reset();
        _focusedView = mode;
        if (mode == FocusedViewMode.FullScreen) WindowState = WindowState.FullScreen;
        _focusedViewBar.ShowMode(mode == FocusedViewMode.Zen ? "Zen / distraction-free — active document" : mode + " view"
                              , mode == FocusedViewMode.Presentation);
        ApplyView();
        ApplyShellLayout();
        if (mode == FocusedViewMode.Zen) Current?.Editor.TextArea.Focus();
        else if (mode == FocusedViewMode.Presentation) _focusedViewBar.ExitButton.Focus();
        _status.Text = "Escape or Exit view restores the previous layout; unsaved work remains protected.";
        return Task.CompletedTask;
    }

    private void ApplyFocusedViewLayout()
    {
        if (_focusedView is not (FocusedViewMode.Zen or FocusedViewMode.Presentation)) return;
        _fileActionRow.ApplyVisibility(_preferences.ShowWorkspaceActions, suppressed: true);
        _commandBar.IsVisible = _sideCommandHost.IsVisible = _tabs.IsVisible = false;
        _sidebar.IsVisible = _outlineHost.IsVisible = _helpHost.IsVisible = _contentSearchHost.IsVisible = _toolRail.IsVisible = false;
        _splitters[0].IsVisible = _splitters[1].IsVisible = false;
        foreach (var index in new[] { 0, 1, 3, 4, 5 }) _workbench.ColumnDefinitions[index].Width = new GridLength(0);
        _editorHost.IsVisible = _focusedView == FocusedViewMode.Zen;
        _preview.IsVisible = !_editorHost.IsVisible;
        _splitters[2].IsVisible = false;
        WorkbenchPaneGeometry.ApplyEditorSplit(_documentGrid, _editorHost.IsVisible, _preview.IsVisible, _paneLayout.EditorFraction);
    }

    private void ExitFocusedView()
    {
        if (_focusedView == FocusedViewMode.Standard) return;
        var presentation = _focusedView == FocusedViewMode.Presentation;
        var target = Current;
        var horizontal = presentation && ReferenceEquals(target, _focusedTab) ? _focusedHorizontalOffset : target?.Editor.HorizontalOffset ?? 0;
        var vertical = presentation && ReferenceEquals(target, _focusedTab) ? _focusedVerticalOffset : target?.Editor.VerticalOffset ?? 0;
        _previewScrollSynchronization.Reset();
        _focusedView = FocusedViewMode.Standard;
        _focusedViewBar.IsVisible = false;
        WindowState = _previousWindowState;
        _commandBar.IsVisible = _tabs.IsVisible = _toolRail.IsVisible = true;
        _helpHost.IsVisible = _focusedHelpVisible;
        ApplyToolbarPreferences();
        RefreshFileActionRow();
        ApplyShellLayout();
        ApplyView();
        Dispatcher.UIThread.Post(() =>
        {
            if (_focusedView != FocusedViewMode.Standard || !ReferenceEquals(target, Current) || target is null) return;
            target.Editor.ScrollToHorizontalOffset(horizontal);
            target.Editor.ScrollToVerticalOffset(vertical);
            if (_viewMode.SelectedIndex != 2) target.Editor.TextArea.Focus();
        }, DispatcherPriority.Loaded);
        _status.Text = "Previous layout restored; document buffers and Undo retained.";
    }

    private bool HandleFocusedViewKey(KeyEventArgs eventArgs)
    {
        if (eventArgs.KeyModifiers != KeyModifiers.None) return false;
        if (eventArgs.Key == Key.F11)
        {
            _ = SetFocusedViewAsync(FocusedViewMode.FullScreen);
            return true;
        }
        if (eventArgs.Key != Key.Escape || _focusedView == FocusedViewMode.Standard) return false;
        ExitFocusedView();
        return true;
    }

    private bool HandlePreviewViewRequest(Uri uri)
    {
        if (uri.Scheme != "axiom-view") return false;
        if (Current is not { } tab || uri.AbsolutePath != "/" + tab.Token || uri.Query.Length != 0 || uri.Fragment.Length != 0) return true;
        Dispatcher.UIThread.Post(async () =>
        {
            if (!ReferenceEquals(tab, Current) || uri.AbsolutePath != "/" + tab.Token) return;
            if (uri.Host == "exit") ExitFocusedView();
            else if (uri.Host == "fullscreen") await SetFocusedViewAsync(FocusedViewMode.FullScreen);
        });
        return true;
    }

    private async Task MovePresentationPageAsync(double direction)
    {
        if (_focusedView != FocusedViewMode.Presentation || Current is not { } tab || _previewLocationToken != tab.Token) return;
        try
        {
            var token = System.Text.Json.JsonSerializer.Serialize(tab.Token);
            await _preview.InvokeScript($"document.documentElement.dataset.linkToken === {token} && (window.scrollBy({{top:window.innerHeight * {direction.ToString(System.Globalization.CultureInfo.InvariantCulture)},behavior:'smooth'}}),true)");
        }
        catch (Exception error)
        {
            _status.Text = "Preview navigation unavailable; Exit view remains available: " + error.Message;
        }
    }
}
