using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchDensityTests
{
    [AvaloniaFact]
    public void BothToolbarPlacementsAndTabsUseTheSameReversibleDensity()
    {
        var topButton = new Button();
        var sideButton = new Button();
        var top = new StackPanel { Children = { topButton } };
        var side = new StackPanel { Children = { sideButton } };
        var commandBar = new Border();
        var items = new[] { "First", "Second" };
        var tabs = new ListBox { ItemsSource = items, SelectedItem = items[1] };
        WorkbenchDensity.Apply(commandBar, [top, side], tabs, true);
        Assert.Equal(new Thickness(4, 1), commandBar.Padding);
        Assert.Equal(12, tabs.FontSize);
        Assert.Equal(28, topButton.MinWidth);
        Assert.Equal(28, sideButton.MinHeight);
        WorkbenchDensity.Apply(commandBar, [top, side], tabs, false);
        Assert.Equal(new Thickness(6, 3), commandBar.Padding);
        Assert.Equal(14, tabs.FontSize);
        Assert.Equal(30, topButton.MinWidth);
        Assert.Equal(30, sideButton.MinHeight);
        Assert.Same(items, tabs.ItemsSource);
        Assert.Equal(items[1], tabs.SelectedItem);
    }

    [AvaloniaFact]
    public void DensitySettingsAreAnOptionalHostBackedField()
    {
        var values = new WorkbenchAppearanceValues("System", "Quiet", 15, true, true);
        var settings = new WorkbenchSettingsWindow("Settings", values);
        Assert.Null(settings.DensityField);
        var density = settings.ConfigureDensity(true);
        Assert.Same(density, settings.DensityField);
        Assert.True(density.IsChecked);
        density.IsChecked = false;
        Assert.False(settings.DensityField!.IsChecked);
        Assert.Throws<InvalidOperationException>(() => settings.ConfigureDensity(false));
    }
}
