using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchCommandPaletteTests
{
    [AvaloniaFact]
    public async Task SearchOmitsMissingCapabilitiesAndCancelNeverExecutesOrReturnsACommand()
    {
        var calls = 0;
        var source = new WorkbenchCommandRegistry([]);
        source.Register(new WorkbenchCommand("save", "Save", () =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => WorkbenchCommandAvailability.Available));
        var owner = new Window();
        owner.Show();
        try
        {
            var palette = new WorkbenchCommandPaletteWindow(source, [new("save", "Save", "Ctrl+J"), new("analysis", "Excluded analysis")]);
            var result = palette.ShowDialog<string?>(owner);
            Assert.Single(palette.Results.ItemsSource!.Cast<WorkbenchCommandPaletteEntry>());
            palette.Search.Text = "analysis";
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, palette.Results.ItemCount);
            Assert.False(palette.RunButton.IsEnabled);
            palette.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await result);
            Assert.Equal(0, calls);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task SelectionRechecksAvailabilityAndReturnsAnIdWithoutExecutingTheHostAction()
    {
        var allowed = true;
        var calls = 0;
        var source = new WorkbenchCommandRegistry([]);
        source.Register(new WorkbenchCommand("save", "Save", () =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => new(allowed, allowed ? null : "Save blocked by policy.")));
        var owner = new Window();
        owner.Show();
        try
        {
            var palette = new WorkbenchCommandPaletteWindow(source, [new("save", "Save", "Ctrl+J")]);
            var result = palette.ShowDialog<string?>(owner);
            allowed = false;
            palette.RunButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(result.IsCompleted);
            Assert.False(palette.RunButton.IsEnabled);
            Assert.Contains("Save blocked by policy.", Assert.Single(palette.Results.ItemsSource!.Cast<WorkbenchCommandPaletteEntry>()).Display);
            allowed = true;
            palette.Search.Text = "SAVE";
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Contains("Ctrl+J", Assert.Single(palette.Results.ItemsSource!.Cast<WorkbenchCommandPaletteEntry>()).Display);
            palette.RunButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("save", await result);
            Assert.Equal(0, calls);
        }
        finally
        {
            owner.Close();
        }
    }
}
