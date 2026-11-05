using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchOperationProgressTests
{
    [AvaloniaFact]
    public void ProgressShowsOnlyBackedCancellationAndSupportsDeterminateUpdates()
    {
        var progress = new WorkbenchOperationProgress();
        var calls = 0;
        progress.CancelButton.Click += (_, _) => calls++;
        Assert.False(progress.IsVisible);
        progress.Show("Loading", null, false);
        Assert.True(progress.IsVisible);
        Assert.True(progress.Progress.IsIndeterminate);
        Assert.False(progress.CancelButton.IsVisible);
        progress.Show("Downloading", 42, true);
        Assert.False(progress.Progress.IsIndeterminate);
        Assert.Equal(42, progress.Progress.Value);
        Assert.True(progress.CancelButton.IsVisible);
        progress.CancelButton.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Assert.Equal(1, calls);
        progress.Hide();
        Assert.False(progress.IsVisible);
    }
}
