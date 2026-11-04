using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchSpellingMenuTests
{
    [AvaloniaFact]
    public void SuggestionsAndIgnoreInvokeHostActionsWhileUnavailableDictionaryActionIsDisabled()
    {
        string? replacement = null;
        var ignored = false;
        var menu = WorkbenchSpellingMenu.Create("speling", ["spelling"], value => replacement = value, () => ignored = true, () => { }, false);
        var items = menu.Items.OfType<MenuItem>().ToArray();
        Assert.Equal("Spelling: speling", menu.Header);
        Assert.False(items[2].IsEnabled);
        items[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal("spelling", replacement);
        Assert.True(ignored);
    }
}
