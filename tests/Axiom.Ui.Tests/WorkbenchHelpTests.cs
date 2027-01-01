using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchHelpTests
{
    [AvaloniaFact]
    public void SearchAndPassageSelectionUseOnlyContributedTopicsAndActions()
    {
        var calls = new List<(string Topic, string? Query, string? Excerpt)>();
        var closed = false;
        var browser = new WorkbenchHelpBrowser([new("first", "First"), new("second", "Second")]
                                             , query => string.IsNullOrWhiteSpace(query) ? [] : [new("second", "Second — retained draft", "retained draft")]
                                             , (topic, query, excerpt) =>
        {
            calls.Add((topic, query, excerpt));
            return Task.CompletedTask;
        }, new TextBlock { Text = "Host reader" }, new WorkbenchHelpActions(() => closed = true));
        var owner = new Window { Content = browser };
        owner.Show();
        try
        {
            browser.SelectTopic("first");
            Assert.Equal("first", calls[^1].Topic);
            browser.Search.Text = "draft";
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, browser.Results.ItemCount);
            browser.Results.SelectedIndex = 0;
            Assert.Equal(("second", "draft", "retained draft"), calls[^1]);
            Assert.Equal("second", browser.SelectedTopic!.Key);
            Assert.Single(browser.GetLogicalDescendants().OfType<Button>());
            browser.GetLogicalDescendants().OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(closed);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task SearchAndNavigationFailuresStayVisibleAndOptionalActionsRequireCallbacks()
    {
        var resized = 0d;
        var walkthroughs = 0;
        var browser = new WorkbenchHelpBrowser([new("topic", "Topic")]
                                             , _ => throw new IOException("Search unavailable")
                                             , (_, _, _) => Task.FromException(new IOException("Reader unavailable"))
                                             , new TextBlock()
                                             , new WorkbenchHelpActions(() => { }, delta => resized += delta, () => walkthroughs++));
        var owner = new Window { Content = browser };
        owner.Show();
        try
        {
            browser.Search.Text = "query";
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, browser.Results.ItemCount);
            Assert.Contains("Search unavailable", browser.Status.Text);
            browser.SelectTopic("topic");
            await browser.NavigateSelectionAsync();
            Assert.Contains("Reader unavailable", browser.Status.Text);
            var buttons = browser.GetLogicalDescendants().OfType<Button>().ToArray();
            Assert.Equal(4, buttons.Length);
            buttons.Single(button => Equals(button.Content, "+")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            buttons.Single(button => Equals(button.Content, "Guided walkthrough")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(40, resized);
            Assert.Equal(1, walkthroughs);
            Assert.True(owner.IsVisible);
        }
        finally
        {
            owner.Close();
        }
    }

    [Fact]
    public void PassageNavigationQuotesHostValuesAsData()
    {
        const string hostile = "\"); window.unexpected = true; //";
        var script = WorkbenchHelpNavigation.Script(hostile, hostile, hostile);
        Assert.Contains(System.Text.Json.JsonSerializer.Serialize(hostile), script);
        Assert.DoesNotContain("getElementById(\"\"); window.unexpected", script);
    }
}
