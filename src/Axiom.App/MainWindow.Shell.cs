using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly Border _commandBar = new()
                                          {
                                              BorderThickness = new Thickness(0
                                                                            , 0
                                                                            , 0
                                                                            , 1)
                                            , Padding         = new Thickness(6
                                                                            , 3)
                                          };
    private readonly Border _sidebar = new()
                                       {
                                           BorderThickness = new Thickness(0
                                                                         , 0
                                                                         , 1
                                                                         , 0)
                                         , Padding         = new Thickness(8)
                                       };
    private readonly WorkbenchStatusBar _statusBar = new();
    private readonly Border _noticeBar = new()
                                         {
                                             Padding   = new Thickness(10
                                                                     , 6)
                                           , IsVisible = false
                                         };
    private readonly Border _outlineHost = new()
                                           {
                                               BorderThickness = new Thickness(1
                                                                             , 0
                                                                             , 0
                                                                             , 0)
                                             , Padding         = new Thickness(8)
                                           };
    private readonly Border _toolRail = new()
                                        {
                                            BorderThickness = new Thickness(1
                                                                          , 0
                                                                          , 0
                                                                          , 0)
                                        };
    private readonly WorkbenchFrame _workbench = new();
    private readonly ListBox _outline = new();
    private readonly TextBlock _statistics = new();
    private readonly TextBlock _recoveryStatus = new()
                                                 {
                                                     Text                = "Recovery ready"
                                                   , HorizontalAlignment = HorizontalAlignment.Right
                                                 };
    private readonly TextBlock _buildIdentity = new();
    private readonly TextBlock _windowTitle = new()
                                              {
                                                  Text              = "Axiom Markdown"
                                                , VerticalAlignment = VerticalAlignment.Center
                                                , Margin            = new Thickness(12
                                                                                  , 0)
                                                , TextTrimming      = TextTrimming.CharacterEllipsis
                                              };
    private readonly WorkbenchCaptionButtons _captionButtons = new();
    private readonly List<Button> _menuButtons = [];
    private readonly List<MenuItem> _commandGroups = [];
    private Button _mainMenuButton = null!;
    private readonly List<GridSplitter> _splitters = [];
    private Button _readingMode = null!;
    private Control BuildCommandBar()
    {
        Styles.Add(new StyleInclude(new Uri("avares://Axiom.Markdown/")) { Source = new Uri("avares://Axiom.Markdown/ShellStyles.axaml") });
        var commands = _topCommands;
        var groups = BuildMenu();
        RegisterToolbarCommands();
        foreach (var group in groups.Items.OfType<MenuItem>().ToArray())
        {
            groups.Items.Remove(group);
            _commandGroups.Add(group);
        }

        var menu = WorkbenchMenu.Compose(_commandGroups);
        menu.Opening += (_, _) => _sharedMenuBuilder.Refresh();

        _mainMenuButton = new Button
                          {
                              Content = new WorkbenchIcon(WorkbenchIcons.GeometryFor("menu"))
                            , Flyout  = menu
                          };
        _mainMenuButton.Classes.Add("toolbar-icon");
        _mainMenuButton.Classes.Add("quiet-menu");
        AutomationProperties.SetName(_mainMenuButton, "Main menu: File Edit Format Tools View Help");
        ToolTip.SetTip(_mainMenuButton, "Main menu — F10; Alt+F/E/M/T/V/H opens a section");
        _menuButtons.Add(_mainMenuButton);
        commands.Children.Insert(0, _mainMenuButton);
        InitializeFileActionRow();
        commands.Children.Add(_fileActionToggle);
        ApplyToolbarPreferences();
        var titleRegion = new Border
                          {
                              Child      = _windowTitle
                            , Background = Brushes.Transparent
                            , MinWidth   = 40
                          };
        WindowDecorationProperties.SetElementRole(titleRegion, WindowDecorationsElementRole.TitleBar);
        _captionButtons.Attach(this, "Axiom Markdown");
        var layout = new WorkbenchTitleBar();
        layout.SetRegions(commands, titleRegion, _captionButtons);
        _commandBar.Child = layout;
        return _commandBar;
    }

    private void OpenMainMenu(int section = -1)
    {
        var title = section >= 0 && section < _commandGroups.Count
            ? _commandGroups[section].Header?.ToString()?.Replace("_", "")
            : null;
        ExitFocusedView();
        WorkbenchMenu.Open(_mainMenuButton, title);
    }

    private Button IconButton(string     name
                            , string     hint
                            , string     geometry
                            , Func<Task> action)
    {
        var button = new Button { Content = new WorkbenchIcon(geometry) };
        button.Classes.Add("toolbar-icon");
        AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, hint);
        button.Click += async (_, _) => await RunAsync(action);
        return button;
    }

    private GridSplitter ShellSplitter(int column, string accessibleName)
    {
        var splitter = new GridSplitter
                       {
                           Width               = 5
                         , HorizontalAlignment = HorizontalAlignment.Stretch
                         , ResizeDirection     = GridResizeDirection.Columns
                         , ResizeBehavior      = GridResizeBehavior.PreviousAndNext
                       };
        Grid.SetColumn(splitter, column);
        AutomationProperties.SetName(splitter, accessibleName);
        WirePaneSplitter(splitter);
        _splitters.Add(splitter);
        return splitter;
    }

    private Task ToggleReadingModeAsync()
    {
        ExitFocusedView();
        _viewMode.SelectedIndex = _viewMode.SelectedIndex == 2 ? 0 : 2;
        return Task.CompletedTask;
    }

    private void ApplyShellLayout()
    {
        WorkbenchWindowChrome.Apply(this, _captionButtons, _preferences.CompactTitleBar);
        _sidebar.IsVisible                    = _preferences.ShowFileNavigator;
        _splitters[0].IsVisible               = _preferences.ShowFileNavigator;
        var available = Math.Max(620, Bounds.Width - (_helpHost.IsVisible ? WorkbenchPaneGeometry.HelpWidth(_helpWidth, Bounds.Width) : 0));
        var navigatorWidth = WorkbenchPaneGeometry.SidebarWidth(_paneLayout.NavigatorWidth, available);
        _workbench.ColumnDefinitions[0].Width = new GridLength(_preferences.ShowFileNavigator ? navigatorWidth : 0);
        _workbench.ColumnDefinitions[1].Width = new GridLength(_preferences.ShowFileNavigator ? 5 : 0);
        var showToolPane = _preferences.ShowOutline || _helpHost.IsVisible || _contentSearchShown;
        _contentSearchHost.IsVisible           = _contentSearchShown && !_helpHost.IsVisible;
        _outlineHost.IsVisible                = _preferences.ShowOutline && !_helpHost.IsVisible && !_contentSearchShown;
        _splitters[1].IsVisible               = showToolPane;
        _workbench.ColumnDefinitions[3].Width = new GridLength(showToolPane ? 5 : 0);
        var sidebarWidth = _preferences.ShowFileNavigator ? navigatorWidth : 0;
        var toolWidth = _helpHost.IsVisible ? WorkbenchPaneGeometry.HelpWidth(_helpWidth, Bounds.Width)
            : _contentSearchShown ? WorkbenchPaneGeometry.ToolWidth(_paneLayout.SearchWidth, available, sidebarWidth)
            : _preferences.ShowOutline ? WorkbenchPaneGeometry.ToolWidth(_paneLayout.OutlineWidth, available, sidebarWidth, minimum: 200) : 0;
        _workbench.ColumnDefinitions[4].Width = new GridLength(toolWidth);
        ApplyFocusedViewLayout();
        foreach (var button in _menuButtons)
        {
            button.Classes.Set("quiet-menu", _preferences.MenuStyle == MenuStyle.Quiet);
            button.Classes.Set("rounded-menu", _preferences.MenuStyle == MenuStyle.Rounded);
        }
    }

    private void RefreshDocumentChrome()
    {
        if (Current is not { } tab)
        {
            return;
        }

        _windowTitle.Text = tab.Header.Title + " — Axiom Markdown";
        var caret = tab.Editor.TextArea.Caret;
        var words = tab.Session.Text.Split((char[]? )null, StringSplitOptions.RemoveEmptyEntries).Length;
        _statistics.Text = $"{words:N0} words · Ln {caret.Line}, Col {caret.Column}";
        ToolTip.SetTip(_statistics, tab.Session.Path ?? "Unsaved Markdown document");

    }
}
