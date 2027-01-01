using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchOperationMessageTests
{
    [AvaloniaFact]
    public void ComposeRetainsHostMessageAndFailureActions()
    {
        var message = new TextBlock { Text = "Failure remains available" };
        var details = new Button { Content = "Details", IsVisible = false };
        var dismiss = new Button { Content = "Dismiss", IsVisible = false };
        var calls = 0;
        dismiss.Click += (_, _) => calls++;
        var region = new WorkbenchOperationMessage();
        region.Compose(message, details, dismiss);
        region.Compose(message, details, dismiss);
        Assert.Equal(3, region.Children.Count);
        Assert.Equal(0, Grid.GetColumn(message));
        Assert.Equal(1, Grid.GetColumn(details));
        Assert.Equal(2, Grid.GetColumn(dismiss));
        Assert.Equal("Failure remains available", message.Text);
        Assert.False(details.IsVisible);
        dismiss.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, calls);
    }
}
