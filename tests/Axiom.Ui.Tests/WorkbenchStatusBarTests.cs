using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchStatusBarTests
{
    [AvaloniaFact]
    public void RecompositionPreservesHostActionsAndVisibilityWithoutDuplicatingContributions()
    {
        var message = new TextBlock { Text = "Import failed; buffer retained" };
        var recovery = new TextBlock { Text = "Recovery protected" };
        var detail = new Button { Content = "Details" };
        var activity = new Border { IsVisible = false };
        var identity = new TextBlock { Text = "exact build" };
        var calls = 0;
        detail.Click += (_, _) => calls++;
        var bar = new WorkbenchStatusBar();
        bar.Compose(message, [recovery], [detail], identity, [activity]);
        bar.Compose(message, [recovery], [detail], identity, [activity]);
        var layout = Assert.IsType<Grid>(bar.Child);
        Assert.Equal(5, layout.Children.Count);
        Assert.Same(activity, Assert.Single(Assert.IsType<StackPanel>(layout.Children[0]).Children));
        Assert.False(activity.IsVisible);
        Assert.Same(message, layout.Children[1]);
        Assert.Equal("Import failed; buffer retained", message.Text);
        Assert.Same(recovery, Assert.Single(Assert.IsType<StackPanel>(layout.Children[2]).Children));
        Assert.Same(detail, Assert.Single(Assert.IsType<WrapPanel>(layout.Children[3]).Children));
        detail.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, calls);
        var palette = WorkbenchAppearance.Resolve("Light", ThemeVariant.Dark);
        bar.ApplyPalette(palette);
        Assert.Same(palette.Page, bar.Background);
        Assert.Same(palette.Border, bar.BorderBrush);
    }
}
