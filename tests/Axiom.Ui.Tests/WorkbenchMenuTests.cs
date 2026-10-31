using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchMenuTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MissingCapabilityHasNoMenuOrInvocationRoute(bool includeAnalysis)
    {
        var invoked = false;
        var commands = new WorkbenchCommandRegistry(includeAnalysis ? ["analysis"] : []);
        commands.Register(new WorkbenchCommand("document.analysis"
                                            , "Analyze document"
                                            , () =>
                                              {
                                                  invoked = true;
                                                  return Task.CompletedTask;
                                              }
                                            , () => WorkbenchCommandAvailability.Available
                                            , "analysis"));
        var group = new MenuItem { Header = "Analysis" };
        var builder = new WorkbenchMenuBuilder(commands);
        builder.AddAction(group, "document.analysis");
        var menu = WorkbenchMenu.Compose([group]);

        Assert.Equal(includeAnalysis ? 1 : 0, menu.Items.Count);
        Assert.Equal(includeAnalysis, await commands.ExecuteAsync("document.analysis"));
        Assert.Equal(includeAnalysis, invoked);
    }

    [AvaloniaFact]
    public async Task PolicyChangeAfterMenuCreationBlocksInvocationAndExplainsDenial()
    {
        var enabled = true;
        var invoked = false;
        var commands = new WorkbenchCommandRegistry(["terminal"]);
        commands.Register(new WorkbenchCommand("workspace.terminal"
                                            , "Open terminal"
                                            , () =>
                                              {
                                                  invoked = true;
                                                  return Task.CompletedTask;
                                              }
                                            , () => new(enabled, enabled ? null : "Terminal disabled by organization policy.")
                                            , "terminal"));
        var group = new MenuItem { Header = "Tools" };
        var builder = new WorkbenchMenuBuilder(commands);
        builder.AddAction(group, "workspace.terminal");
        var item = Assert.IsType<MenuItem>(Assert.Single(group.Items));
        Assert.True(item.IsEnabled);

        enabled = false;
        Assert.False(await commands.ExecuteAsync("workspace.terminal"));
        builder.Refresh();

        Assert.False(invoked);
        Assert.False(item.IsEnabled);
        Assert.Equal("Terminal disabled by organization policy.", ToolTip.GetTip(item));
        Assert.Equal("Terminal disabled by organization policy.", AutomationProperties.GetHelpText(item));
        Assert.Single(WorkbenchMenu.Compose([group]).Items);

        enabled = true;
        builder.Refresh();
        Assert.True(item.IsEnabled);
        Assert.Null(ToolTip.GetTip(item));
        Assert.True(await commands.ExecuteAsync("workspace.terminal"));
    }

    [AvaloniaFact]
    public void CapabilityFilteringPreservesOtherGroupsAndTheirOrder()
    {
        var commands = new WorkbenchCommandRegistry([]);
        commands.Register(new WorkbenchCommand("document.save"
                                            , "Save"
                                            , () => Task.CompletedTask
                                            , () => WorkbenchCommandAvailability.Available));
        var builder = new WorkbenchMenuBuilder(commands);
        var file = new MenuItem { Header = "File" };
        var analysis = new MenuItem { Header = "Analysis" };
        var help = new MenuItem { Header = "Help" };
        builder.AddAction(file, "document.save");
        Assert.False(builder.AddAction(analysis, "document.analysis"));
        help.Items.Add(new MenuItem { Header = "About" });

        var menu = WorkbenchMenu.Compose([file, analysis, help]);

        Assert.Equal(new[] { "File", "Help" }, menu.Items.OfType<MenuItem>().Select(group => group.Header));
        Assert.Equal("document.save", Assert.IsType<MenuItem>(Assert.Single(file.Items)).Tag);
    }

    [AvaloniaFact]
    public void DuplicateCommandCannotSilentlyRedirectExistingAction()
    {
        var commands = new WorkbenchCommandRegistry([]);
        var command = new WorkbenchCommand("document.save"
                                         , "Save"
                                         , () => Task.CompletedTask
                                         , () => WorkbenchCommandAvailability.Available);
        commands.Register(command);

        Assert.Throws<ArgumentException>(() => commands.Register(command with { Title = "Different action" }));
        Assert.Same(command, commands.Find("document.save"));
    }

    [AvaloniaFact]
    public void SharedIconFollowsButtonForegroundAndRetainsCaptionSizing()
    {
        var icon = new WorkbenchIcon(WorkbenchIcons.GeometryFor("close")) { Width = 12, Height = 12 };
        var button = new Button { Content = icon, Foreground = Brushes.Red };
        var window = new Window { Content = button };
        try
        {
            window.Show();
            var path = Assert.IsType<Avalonia.Controls.Shapes.Path>(icon.Child);
            Assert.Equal(Brushes.Red, path.Stroke);
            button.Foreground = Brushes.Blue;
            Assert.Equal(Brushes.Blue, path.Stroke);
            Assert.Equal(12, icon.Width);
            Assert.Equal(12, icon.Height);
        }
        finally
        {
            window.Close();
        }
    }
}
