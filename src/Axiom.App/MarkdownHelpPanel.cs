using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Platform;
using Axiom.Core;

namespace Axiom.App;

internal sealed class MarkdownHelpPanel : UserControl
{
    private readonly NativeWebView _view = new();
    private readonly NativeHtmlContent _content;
    private readonly DocumentStructure _guide;
    private readonly string _markdown;
    private readonly TextBlock _sanitizationNotice = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private AppearancePreference _appearance;
    private bool _ready;

    internal WorkbenchHelpBrowser Browser { get; }
    internal NativeWebView PreviewForReview => _view;

    internal MarkdownHelpPanel(string                 cacheRoot
                             , AppearancePreference appearance
                             , Action               close
                             , Action<double>?      resize = null
                             , Action?              walkthrough = null)
    {
        _appearance = appearance;
        var markdown = _markdown = MarkdownOfflineHelp.Read();
        _guide = new MarkdownStructureService().Parse(markdown);
        _content = new(Path.Combine(cacheRoot, "HelpHtml"));
        var reader = new DockPanel { Children = { _sanitizationNotice, _view } };
        DockPanel.SetDock(_sanitizationNotice, Dock.Top);
        Browser = new WorkbenchHelpBrowser(_guide.Headings.Select(heading => new WorkbenchHelpTopic(heading.Fragment, heading.Text)).ToArray()
                                        , query => new HelpSearchService().Search(markdown, query)
                                            .Select(match => new WorkbenchHelpMatch(match.Fragment, match.Label, match.Excerpt)).ToArray()
                                        , NavigateAsync
                                        , reader
                                        , new WorkbenchHelpActions(close, resize, walkthrough));
        AutomationProperties.SetName(_view, "Offline Markdown Help content");
        Content = Browser;
        _view.EnvironmentRequested += (_, args) =>
        {
            if (args is WindowsWebView2EnvironmentRequestedEventArgs windows) windows.UserDataFolder = Path.Combine(cacheRoot, "OfflineHelpCache");
        };
        _view.AdapterCreated += (_, _) =>
        {
            PreviewBrowserPolicy.Attach(_view, _content);
            LoadContent();
        };
        _view.NavigationCompleted += async (_, args) =>
        {
            _ready = args.IsSuccess;
            await Browser.NavigateSelectionAsync();
        };
        _view.NavigationStarted += (_, args) =>
        {
            if (args.Request is { } uri && uri.Scheme is not "about" and not "data" && !_content.Allows(uri)) args.Cancel = true;
        };
        _view.NewWindowRequested += (_, args) => args.Handled = true;
        DetachedFromVisualTree += (_, _) => _content.Dispose();
    }

    internal void SetAppearance(AppearancePreference appearance)
    {
        if (_appearance == appearance) return;
        _appearance = appearance;
        if (_ready) LoadContent();
    }

    private void LoadContent()
    {
        try
        {
            var report = new MarkdownPreviewService().RenderWithReport(_markdown, null, _appearance, null, "offline-help");
            _sanitizationNotice.IsVisible = report.Changes.Count > 0 || report.RemoteImages.Count > 0;
            _sanitizationNotice.Text = "Help content sanitization: " + string.Join("; ", report.Changes)
                + (report.RemoteImages.Count > 0 ? " External images remain blocked." : "");
            _content.Load(_view, report.Html);
        }
        catch (Exception error)
        {
            Browser.Status.Text = "Help content could not load: " + error.Message;
        }
    }

    internal void SelectContext(string? context)
    {
        if (context is null && Browser.SelectedTopic is not null) return;
        var topic = _guide.Headings.FirstOrDefault(heading => context is not null && heading.Text.Contains(context, StringComparison.OrdinalIgnoreCase))
            ?? _guide.Headings.FirstOrDefault();
        Browser.SelectTopic(topic?.Fragment);
    }

    private async Task NavigateAsync(string topicKey, string? query, string? excerpt)
    {
        if (_ready) await _view.InvokeScript(WorkbenchHelpNavigation.Script(topicKey, query, excerpt));
    }
}
