using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchToolbarTests
{
    [AvaloniaTheory]
    [InlineData(WorkbenchToolbarPlacement.Top)]
    [InlineData(WorkbenchToolbarPlacement.Side)]
    public void LayoutPreservesMandatoryMenuFiltersAbsentCommandsAndHonorsContext(WorkbenchToolbarPlacement placement)
    {
        var menu = new Button { Content = "Main menu" };
        var top = new StackPanel { Children = { menu } };
        var side = new StackPanel();
        var save = new Button();
        var pin = new Button();
        IReadOnlyDictionary<string, Control> controls = new Dictionary<string, Control>
                                                        {
                                                            ["save"] = save
                                                          , ["pin"]  = pin
                                                        };
        WorkbenchToolbarLayout.Apply(top, side, controls, ["absent", "pin", "save"], placement, commandId => commandId != "pin");
        Assert.Same(menu, top.Children[0]);
        Assert.False(pin.IsVisible);
        Assert.True(save.IsVisible);
        var selectedPanel = placement == WorkbenchToolbarPlacement.Top ? top : side;
        Assert.Equal(new Control[] { pin, save }, selectedPanel.Children.Where(control => !ReferenceEquals(control, menu)));
        WorkbenchToolbarLayout.ApplyVisibility(controls, ["pin"], _ => true);
        Assert.True(pin.IsVisible);
        Assert.False(save.IsVisible);
        WorkbenchToolbarLayout.Apply(top, side, controls, [], placement);
        Assert.Single(top.Children);
        Assert.Empty(side.Children);
    }

    [AvaloniaFact]
    public void InvalidOrderDoesNotDetachLiveToolbarControls()
    {
        var button = new Button();
        var top = new StackPanel { Children = { button } };
        var side = new StackPanel();
        var controls = new Dictionary<string, Control> { ["save"] = button };
        Assert.Throws<ArgumentException>(() => WorkbenchToolbarLayout.Apply(top, side, controls, ["save", "save"], WorkbenchToolbarPlacement.Top));
        Assert.Same(top, button.Parent);
    }

    [AvaloniaFact]
    public async Task CustomizationReordersAndAppliesOnlyTheHostsAvailableCommands()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchToolbarWindow([new("new", "New", "New"), new("save", "Save", "Save")], "new,save", "save,unavailable,new");
            var result = dialog.ShowDialog<string?>(owner);
            Assert.Equal(new[] { "save", "new" }, dialog.Items.Select(item => item.Command.Id));
            dialog.Choices.SelectedIndex = 0;
            Click(dialog, "Move down");
            dialog.Items.Single(item => item.Command.Id == "new").Visible = false;
            Click(dialog, "Apply");
            Assert.Equal("unavailable,save", await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task CustomizationOffersOnlyRegisteredCommandsAndPreservesHiddenSelections()
    {
        var source = new WorkbenchCommandRegistry([]);
        source.Register(new WorkbenchCommand("document.save"
                                            , "Save"
                                            , () => Task.CompletedTask
                                            , () => WorkbenchCommandAvailability.Available));
        source.Register(new WorkbenchCommand("application.update"
                                            , "Update"
                                            , () => Task.CompletedTask
                                            , () => new(false, "Updates are disabled by policy.")));
        var owner = new Window();
        owner.Show();
        try
        {
            var commands = new[]
                          {
                              new WorkbenchToolbarCommand("document.save", "Save", "Save document")
                            , new WorkbenchToolbarCommand("document.import", "Import", "Import document")
                            , new WorkbenchToolbarCommand("application.update", "Update", "Check for updates")
                          };
            var dialog = new WorkbenchToolbarWindow(commands
                                                  , "document.save,document.import,application.update"
                                                  , "document.save,document.import,application.update"
                                                  , WorkbenchToolbarPlacement.Top
                                                  , source);
            var result = dialog.ShowDialog<string?>(owner);

            Assert.Equal(new[] { "document.save", "application.update" }, dialog.Items.Select(item => item.Command.Id));
            Assert.True(dialog.Items.Single(item => item.Command.Id == "application.update").Visible);

            Click(dialog, "Apply");

            Assert.Equal("document.import,document.save,application.update", await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task ResetThenCancelDoesNotApplyAReplacementSelection()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchToolbarWindow([new("save", "Save", "Save")], "save", "", WorkbenchToolbarPlacement.Side);
            var result = dialog.ShowDialog<string?>(owner);
            Click(dialog, "Reset");
            Assert.True(dialog.Items[0].Visible);
            Assert.Equal(WorkbenchToolbarPlacement.Top, dialog.Placement);
            Click(dialog, "Cancel");
            Assert.Null(await result);
        }
        finally
        {
            owner.Close();
        }
    }

    private static void Click(Window window, string title)
    {
        var button = window.GetLogicalDescendants().OfType<Button>().Single(candidate => Equals(candidate.Content, title));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
