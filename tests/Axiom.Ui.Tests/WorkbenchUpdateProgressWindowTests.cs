using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchUpdateProgressWindowTests
{
    [AvaloniaFact]
    public void ShowsImmediateProgressAndInvokesOnlyTheSuppliedCancellation()
    {
        var cancellations = 0;
        var window = new WorkbenchUpdateProgressWindow(() => cancellations++, "Edition update", "Checking…");
        Assert.Equal("Checking…", window.Message.Text);
        Assert.True(window.Progress.IsIndeterminate);
        window.SetProgress("Downloading…", 42);
        Assert.False(window.Progress.IsIndeterminate);
        Assert.Equal(42, window.Progress.Value);
        window.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, cancellations);
        Assert.False(window.CancelButton.IsEnabled);
    }
}
