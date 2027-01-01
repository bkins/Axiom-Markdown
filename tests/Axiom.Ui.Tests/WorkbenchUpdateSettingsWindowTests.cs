using Avalonia.Headless.XUnit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchUpdateSettingsWindowTests
{
    [AvaloniaFact]
    public void InitializesFromHostPreferencesWithoutSavingThem()
    {
        var current = new WorkbenchUpdateSettings("preview", true);
        var window = new WorkbenchUpdateSettingsWindow(current);
        Assert.Equal(1, window.ChannelField.SelectedIndex);
        Assert.True(window.AutomaticField.IsChecked);
        window.ChannelField.SelectedIndex = 0;
        window.AutomaticField.IsChecked = false;
        Assert.Equal("preview", current.Channel);
        Assert.True(current.AutomaticChecks);
    }
}
