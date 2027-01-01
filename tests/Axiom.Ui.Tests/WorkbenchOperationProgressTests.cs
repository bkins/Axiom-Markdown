using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Controls;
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

    [AvaloniaFact]
    public void ComposeAdoptsHostControlsAndRetainsTheirActions()
    {
        var progress = new ProgressBar();
        var message = new TextBlock { Text = "Host progress" };
        var cancel = new Button { Content = "Cancel host operation" };
        var formerParent = new StackPanel { Children = { progress, message, cancel } };
        var calls = 0;
        cancel.Click += (_, _) => calls++;
        var region = new WorkbenchOperationProgress();
        region.Compose(progress, message, cancel);
        Assert.Empty(formerParent.Children);
        Assert.Same(progress, region.Progress);
        Assert.Same(message, region.Message);
        Assert.Same(cancel, region.CancelButton);
        cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, calls);
    }

    [AvaloniaFact]
    public void NarrowActivityWrapsWithoutLosingTheCancelAction()
    {
        var region = new WorkbenchOperationProgress();
        region.CancelButton.Content = "Cancel search";
        region.Show("Searching saved Markdown…", null, true);
        var window = new Window { Width = 240, Height = 200, Content = region };
        window.Show();
        window.UpdateLayout();
        var layout = Assert.IsType<WrapPanel>(region.Child);
        Assert.True(region.CancelButton.IsVisible);
        Assert.True(region.CancelButton.Bounds.Right <= layout.Bounds.Width);
        Assert.True(region.Message.Bounds.Right <= layout.Bounds.Width);
        window.Close();
    }
}
