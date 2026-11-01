using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchActionRowTests
{
    [Fact]
    public void CompleteCollapseRemovesPaddingBorderAndActionsFromLayout()
    {
        var row = new WorkbenchActionRow();
        row.Actions.Children.Add(new Button { Content = "Open", Height = 30 });
        var shell = new StackPanel { Children = { row } };
        row.ApplyVisibility(true);
        shell.Measure(new Size(600, 400));
        Assert.True(row.DesiredSize.Height >= 30);
        row.ApplyVisibility(false);
        shell.Measure(new Size(600, 400));
        Assert.Equal(0, row.DesiredSize.Height);
        Assert.Equal(0, shell.DesiredSize.Height);
        row.ApplyVisibility(true, suppressed: true);
        Assert.False(row.IsVisible);
        row.ApplyVisibility(true);
        Assert.True(row.IsVisible && row.Actions.IsVisible);
    }

    [Fact]
    public void ToggleRemainsSeparatelyAccessibleWhenTheRowIsCollapsed()
    {
        var toggle = new Button();
        WorkbenchActionRow.ConfigureToggle(toggle, false);
        Assert.Equal("Show file actions", AutomationProperties.GetName(toggle));
        Assert.True(toggle.IsVisible);
        WorkbenchActionRow.ConfigureToggle(toggle, true);
        Assert.Equal("Hide file actions", ToolTip.GetTip(toggle));
    }
}
