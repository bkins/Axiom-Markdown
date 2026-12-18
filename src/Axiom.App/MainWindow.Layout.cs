using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private void ApplyView()
    {
        var mode = Current?.ViewMode ?? WorkbenchDocumentViewMode.Split;
        _editorHost.IsVisible                    = mode != WorkbenchDocumentViewMode.PreviewOnly;
        _preview.IsVisible                       = mode != WorkbenchDocumentViewMode.EditorOnly;
        WorkbenchPaneGeometry.ApplyDocumentView(_documentGrid, mode, _paneLayout.EditorFraction);
        if (_splitters.Count > 2) _splitters[2].IsVisible = _editorHost.IsVisible && _preview.IsVisible;
        ApplyFocusedViewLayout();
        RefreshDocumentChrome();
        RefreshFeatureMenus();
    }

    private void BuildUserInterface()
    {
        Title             = "Axiom Markdown";
        Width             = 1280;
        Height            = 800;
        MinWidth          = 1000;
        MinHeight         = 580;
        _tabs.ItemsSource = _items;
        InitializeTabDrag();
        _tabs.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<EditorTab>((tab, _) => tab?.Header);
        _tabs.SelectionChanged += (_, _) =>
        {
            if (!_selectingTab && !_projectingWorkStream)
            {
                ActivateCurrent();
                WorkStreamChanged();
            }
        };
        _viewMode.SelectionChanged += (_, _) =>
        {
            if (Current is { } tab && _viewMode.SelectedIndex >= 0)
            {
                tab.ViewMode = (WorkbenchDocumentViewMode)_viewMode.SelectedIndex;
            }

            ApplyView();
        };
        var root = new WorkbenchShell();
        var commands = BuildCommandBar();
        BuildNoticeBar();
        BuildStatusBar();
        _sidebar.Child = BuildFileNavigator();
        _workbench.Children.Add(_sidebar);
        _workbench.Children.Add(ShellSplitter(1, "Resize file navigator"));
        var documents = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        documents.Children.Add(_tabs);
        documents.Children.Add(_documentGrid);
        Grid.SetRow(_documentGrid, 1);
        _workbench.Children.Add(documents);
        Grid.SetColumn(documents, 2);
        _workbench.Children.Add(ShellSplitter(3, "Resize tool pane"));
        BuildOutlinePane();
        _workbench.Children.Add(_outlineHost);
        Grid.SetColumn(_outlineHost, 4);
        _workbench.Children.Add(_helpHost);
        Grid.SetColumn(_helpHost, 4);
        BuildContentSearchPanel();
        _workbench.Children.Add(_contentSearchHost);
        Grid.SetColumn(_contentSearchHost, 4);
        _workbench.Children.Add(_toolRail);
        Grid.SetColumn(_toolRail, 5);
        _documentGrid.Children.Add(_editorHost);
        _documentGrid.Children.Add(ShellSplitter(1, "Resize editor and preview"));
        _documentGrid.Children.Add(_preview);
        Grid.SetColumn(_preview, 2);
        InitializeFocusedViews();
        root.Compose([_focusedViewBar, commands, _documentCommands, _fileActionRow, _noticeBar], _statusBar, _sideCommandHost, _workbench);
        Content = root;
        SizeChanged += (_, _) => ApplyShellLayout();
        AutomationProperties.SetName(_notice, "Preview content changes and external resources");
        AutomationProperties.SetName(_folderFiles, "Markdown files in open workspace");
        AutomationProperties.SetName(_tabs, "Open Markdown documents");
        AutomationProperties.SetName(_preview, "Rendered Markdown preview");
    }

    private void BuildNoticeBar()
    {
        var notices = new DockPanel();
        var actions = new WrapPanel
                      {
                          HorizontalAlignment = HorizontalAlignment.Right
                        , Children            =
                          {
                              _noticeDetails
                            , _loadRemote
                            , _revokeRemote
                          }
                      };
        DockPanel.SetDock(actions, Dock.Right);
        notices.Children.Add(actions);
        notices.Children.Add(_notice);
        _noticeBar.Child = notices;
        _noticeDetails.Click += async (_, _) => await RunAsync(async () => await ChoiceDialog.ShowAsync(this
                                                                                                      , "Preview sanitization details"
                                                                                                      , string.Join("\n"
                                                                                                                  , Current?.Report?.Changes ?? [])
                                                                                                      , "OK"));
        _loadRemote.Click += async (_, _) => await RunAsync(TrustRemoteAsync);
        _revokeRemote.Click += (_, _) =>
        {
            if (Current is not { } tab)
            {
                return;
            }

            tab.RemoteImages.Clear();
            RenderPreview();
        };
    }

    private void BuildStatusBar()
    {
        _status.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
        _status.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
        _buildIdentity.Text  = ApplicationBuildIdentity.FromAssembly(typeof(MainWindow).Assembly).InformationalVersion;
        InitializeOperationFeedback();
        _statusBar.Compose(_operationMessage, [_recoveryStatus], [_statistics], _buildIdentity, [_operationProgress, _searchOperationProgress]);
        AutomationProperties.SetName(_statistics, "Source words and caret position");
        AutomationProperties.SetName(_buildIdentity, "Application version");
    }
}
