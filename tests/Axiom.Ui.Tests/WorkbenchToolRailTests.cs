using Avalonia.Controls;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchToolRailTests
{
    [Fact]
    public void OnlyRegisteredActionsAppearAndAvailabilityIsRecheckedOnActivation()
    {
        var allowed = true;
        var invoked = 0;
        var rail = new WorkbenchToolRail();
        rail.SetActions([new("outline", "Document outline", "≡", () =>
        {
            invoked++;
            return Task.CompletedTask;
        }, () => new(allowed, "Busy"))]);
        Assert.True(rail.HasActions && rail.IsVisible);
        var button = Assert.Single(rail.Buttons);
        allowed = false;
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(0, invoked);
        Assert.False(button.IsEnabled);
        allowed = true;
        rail.Refresh();
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, invoked);
        rail.SetActions([]);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, invoked);
        Assert.False(rail.IsVisible || rail.HasActions);
        Assert.Empty(rail.Buttons);
    }

    [Fact]
    public void InvalidReplacementRetainsTheExistingRegisteredTools()
    {
        var rail = new WorkbenchToolRail();
        var action = new WorkbenchToolAction("help", "Offline Help", "?", () => Task.CompletedTask, () => new(true));
        rail.SetActions([action]);
        Assert.Throws<ArgumentException>(() => rail.SetActions([action, action]));
        Assert.Equal("help", Assert.Single(rail.Buttons).Tag);
    }
}
