using Avalonia.Automation;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchViewBarTests
{
    [Fact]
    public void ExitRemainsAvailableWhilePageActionsFollowPresentationMode()
    {
        var bar = new WorkbenchViewBar();
        Assert.False(bar.IsVisible);
        bar.ShowMode("Presentation", true);
        Assert.True(bar.ExitButton.IsVisible && bar.PreviousButton.IsVisible && bar.NextButton.IsVisible);
        bar.ShowMode("Zen", false);
        Assert.True(bar.IsVisible && bar.ExitButton.IsVisible);
        Assert.False(bar.PreviousButton.IsVisible || bar.NextButton.IsVisible);
        Assert.Equal("Exit focused or full-screen view", AutomationProperties.GetName(bar.ExitButton));
    }
}
