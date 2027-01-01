using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private MarkdownWorkbenchLayout _paneLayout = new();
    private bool _paneLayoutLoaded;

    private void LoadPaneLayout()
    {
        try
        {
            _paneLayout = new WorkbenchLayoutStore(_paths.Root).Load();
        }
        catch (Exception error)
        {
            _status.Text = "Default pane layout used; saved layout retained: " + error.Message;
        }
        _contentSearchShown = _paneLayout.SearchVisible;
        _helpWidth = _paneLayout.HelpWidth;
        _paneLayoutLoaded = true;
    }

    private void WirePaneSplitter(GridSplitter splitter)
    {
        splitter.AddHandler(PointerReleasedEvent, (_, _) => CapturePaneLayout(splitter), RoutingStrategies.Bubble, handledEventsToo: true);
        splitter.KeyUp += (_, eventArgs) =>
        {
            if (eventArgs.Key is Key.Left or Key.Right) CapturePaneLayout(splitter);
        };
    }

    private void CapturePaneLayout(GridSplitter splitter)
    {
        if (!_paneLayoutLoaded || _focusedView != FocusedViewMode.Standard) return;
        var left            = _workbench.ColumnDefinitions[0].ActualWidth;
        var right           = _workbench.ColumnDefinitions[4].ActualWidth;
        var navigatorResize = ReferenceEquals(splitter.Parent, _workbench) && Grid.GetColumn(splitter) == 1;
        var toolResize      = ReferenceEquals(splitter.Parent, _workbench) && Grid.GetColumn(splitter) == 3;
        var editorResize    = ReferenceEquals(splitter.Parent, _documentGrid);
        if (navigatorResize && _sidebar.IsVisible && left >= 180) _paneLayout = _paneLayout with { NavigatorWidth = Math.Clamp(left, 180, 480) };
        if (toolResize && _outlineHost.IsVisible && right >= 200) _paneLayout = _paneLayout with { OutlineWidth = Math.Clamp(right, 200, 480) };
        if (toolResize && _contentSearchHost.IsVisible && right >= 260) _paneLayout = _paneLayout with { SearchWidth = Math.Clamp(right, 260, 480) };
        if (toolResize && _helpHost.IsVisible && right >= 280) _helpWidth = WorkbenchPaneGeometry.HelpWidth(right, Bounds.Width);
        if (editorResize && _viewMode.SelectedIndex == 0)
        {
            _paneLayout = _paneLayout with
            {
                EditorFraction = WorkbenchPaneGeometry.SplitFraction(_documentGrid.ColumnDefinitions[0].ActualWidth
                                                                  , _documentGrid.ColumnDefinitions[2].ActualWidth
                                                                  , _paneLayout.EditorFraction)
            };
        }
        PersistPaneLayout();
    }

    private void PersistPaneLayout()
    {
        if (!_paneLayoutLoaded) return;
        _paneLayout = _paneLayout with
        {
            SearchVisible = _contentSearchShown
          , HelpWidth     = Math.Clamp(_helpWidth, 280, 10000)
        };
        try
        {
            new WorkbenchLayoutStore(_paths.Root).Save(_paneLayout);
        }
        catch (Exception error)
        {
            _status.Text = "Pane layout could not be saved: " + error.Message;
        }
    }

    private Task ResetPaneLayoutAsync()
    {
        ExitFocusedView();
        _paneLayout = new();
        _helpWidth = _paneLayout.HelpWidth;
        _contentSearchShown = false;
        _helpHost.IsVisible = false;
        var defaults = new MarkdownPreferences();
        _preferences = _preferences with
        {
            ShowFileNavigator = defaults.ShowFileNavigator
          , ShowOutline       = defaults.ShowOutline
        };
        ApplyPreferences();
        ApplyView();
        PersistPaneLayout();
        _status.Text = "Pane layout reset; documents and editor mode retained.";
        return Task.CompletedTask;
    }
}
