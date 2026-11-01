using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchHelpBrowser : UserControl
{
    private readonly Func<string, IReadOnlyList<WorkbenchHelpMatch>> _search;
    private readonly Func<string, string?, string?, Task> _navigate;
    private bool _selectingMatch;

    public ComboBox Topics { get; } = new()
    {
        Name                 = "PersistentHelpTopics"
      , DisplayMemberBinding = new Binding(nameof(WorkbenchHelpTopic.Label))
      , HorizontalAlignment  = HorizontalAlignment.Stretch
    };
    public TextBox Search { get; } = new()
    {
        Name            = "HelpSearch"
      , PlaceholderText = "Search Help text"
      , MaxLength       = 200
    };
    public ListBox Results { get; } = new()
    {
        Name                 = "HelpSearchResults"
      , MaxHeight            = 170
      , DisplayMemberBinding = new Binding(nameof(WorkbenchHelpMatch.Label))
    };
    public TextBlock Status { get; } = new()
    {
        Text         = "Browse topics or search the offline guide."
      , TextWrapping = TextWrapping.Wrap
    };
    public WorkbenchHelpTopic? SelectedTopic => Topics.SelectedItem as WorkbenchHelpTopic;

    public WorkbenchHelpBrowser(IReadOnlyList<WorkbenchHelpTopic>                    topics
                              , Func<string, IReadOnlyList<WorkbenchHelpMatch>>     search
                              , Func<string, string?, string?, Task>                navigate
                              , Control                                             content
                              , WorkbenchHelpActions                                actions)
    {
        _search = search;
        _navigate = navigate;
        Topics.ItemsSource = topics;
        AutomationProperties.SetName(Topics, "Browse offline Help topics");
        AutomationProperties.SetName(Search, "Search offline Help headings and body");
        AutomationProperties.SetName(Results, "Matching Help passages");
        Topics.SelectionChanged += async (_, _) =>
        {
            if (!_selectingMatch) await NavigateSelectionAsync();
        };
        Search.TextChanged += (_, _) => SearchText();
        Results.SelectionChanged += async (_, _) => await SelectMatchAsync();
        var buttons = new WrapPanel();
        AddAction(buttons, "Close Help", actions.Close);
        if (actions.Resize is { } resize)
        {
            AddAction(buttons, "−", () => resize(-40), "Narrow Help panel");
            AddAction(buttons, "+", () => resize(40), "Widen Help panel");
        }
        var header = new StackPanel
                     {
                         Margin  = new Thickness(8)
                       , Spacing = 6
                       , ZIndex  = 1
                       , Children = { buttons }
                     };
        if (actions.Walkthrough is { } walkthrough) AddAction(header, "Guided walkthrough", walkthrough, "Open captioned app walkthrough");
        header.Children.Add(Topics);
        header.Children.Add(Search);
        header.Children.Add(Status);
        header.Children.Add(Results);
        var browserRegion = new Border
                            {
                                Child        = content
                              , ClipToBounds = true
                            };
        var layout = new Grid
                     {
                         RowDefinitions = new RowDefinitions("Auto,*")
                       , Children       = { header, browserRegion }
                     };
        Grid.SetRow(browserRegion, 1);
        Content = layout;
    }

    public void SelectTopic(string? key)
    {
        Topics.SelectedItem = Topics.ItemsSource!.Cast<WorkbenchHelpTopic>().FirstOrDefault(topic => topic.Key == key)
            ?? Topics.ItemsSource!.Cast<WorkbenchHelpTopic>().FirstOrDefault();
    }

    public async Task NavigateSelectionAsync(string? query = null, string? excerpt = null)
    {
        if (SelectedTopic is not { } topic) return;
        try
        {
            await _navigate(topic.Key, query, excerpt);
        }
        catch (Exception error)
        {
            Status.Text = "Help navigation failed: " + error.Message;
        }
    }

    private void SearchText()
    {
        try
        {
            var query = Search.Text ?? "";
            var matches = _search(query);
            Results.ItemsSource = matches;
            Status.Text = string.IsNullOrWhiteSpace(query) ? "Enter text to search headings and guidance."
                : matches.Count == 0 ? "No matching Help text." : matches.Count + " matching passages.";
        }
        catch (Exception error)
        {
            Results.ItemsSource = Array.Empty<WorkbenchHelpMatch>();
            Status.Text = "Help search failed: " + error.Message;
        }
    }

    private async Task SelectMatchAsync()
    {
        if (Results.SelectedItem is not WorkbenchHelpMatch match) return;
        _selectingMatch = true;
        try
        {
            SelectTopic(match.TopicKey);
        }
        finally
        {
            _selectingMatch = false;
        }
        await NavigateSelectionAsync(Search.Text, match.Excerpt);
    }

    private static void AddAction(Panel panel, string label, Action action, string? accessibleName = null)
    {
        var button = new Button
                     {
                         Content = label
                       , Margin  = new Thickness(0, 0, 6, 6)
                     };
        if (accessibleName is not null) AutomationProperties.SetName(button, accessibleName);
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }
}
