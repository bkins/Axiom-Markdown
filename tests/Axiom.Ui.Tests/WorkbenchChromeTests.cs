using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchChromeTests
{
    [AvaloniaFact]
    public void CaptionControlsShareGeometryNativeRolesAndCloseGuard()
    {
        var captions = new WorkbenchCaptionButtons();
        var window = new Window { Content = captions };
        captions.Attach(window, "Review host");
        captions.Attach(window, "Review host");
        window.Show();
        void CancelClose(object? sender, WindowClosingEventArgs eventArgs) => eventArgs.Cancel = true;
        try
        {
            var buttons = captions.Children.OfType<Button>().ToArray();
            Assert.Equal(3, buttons.Length);
            Assert.Equal("Minimize Review host", AutomationProperties.GetName(buttons[0]));
            Assert.Equal(WindowDecorationsElementRole.MinimizeButton, WindowDecorationProperties.GetElementRole(buttons[0]));
            Assert.All(buttons, button =>
            {
                Assert.Equal(46, button.Width);
                Assert.Equal(32, button.Height);
                Assert.Equal(HorizontalAlignment.Center, button.HorizontalContentAlignment);
                Assert.Equal(VerticalAlignment.Center, button.VerticalContentAlignment);
                Assert.IsType<WorkbenchIcon>(button.Content);
            });
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(WindowState.Maximized, window.WindowState);
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(WindowState.Normal, window.WindowState);
            window.Closing += CancelClose;
            buttons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(window.IsVisible);
        }
        finally
        {
            window.Closing -= CancelClose;
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TitleRegionsAndSystemTitleFallbackUseOneContract()
    {
        var commands = new StackPanel();
        var title = new Border();
        var captions = new WorkbenchCaptionButtons();
        var frame = new WorkbenchTitleBar();
        frame.SetRegions(commands, title, captions);
        Assert.Equal(0, Grid.GetColumn(commands));
        Assert.Equal(1, Grid.GetColumn(title));
        Assert.Equal(2, Grid.GetColumn(captions));
        Assert.Equal(WindowDecorationsElementRole.TitleBar, WindowDecorationProperties.GetElementRole(title));
        var window = new Window();
        WorkbenchWindowChrome.Apply(window, captions, false);
        Assert.False(window.ExtendClientAreaToDecorationsHint);
        Assert.False(captions.IsVisible);
        Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
        WorkbenchWindowChrome.Apply(window, captions, true);
        Assert.Equal(OperatingSystem.IsWindows(), captions.IsVisible);
    }
}
