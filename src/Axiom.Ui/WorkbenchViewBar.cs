using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchViewBar : Border
{
    private readonly TextBlock _title = new() { VerticalAlignment = VerticalAlignment.Center };
    public Button ExitButton { get; } = new() { Content = "Exit view — Esc" };
    public Button PreviousButton { get; } = new() { Content = "Previous page" };
    public Button NextButton { get; } = new() { Content = "Next page" };

    public WorkbenchViewBar()
    {
        Padding = new Thickness(8, 3);
        IsVisible = false;
        AutomationProperties.SetName(ExitButton, "Exit focused or full-screen view");
        AutomationProperties.SetName(PreviousButton, "Previous presentation page");
        AutomationProperties.SetName(NextButton, "Next presentation page");
        Child = new WrapPanel
        {
            Orientation = Orientation.Horizontal
          , Children    = { _title, ExitButton, PreviousButton, NextButton }
        };
    }

    public void ShowMode(string title, bool presentation)
    {
        _title.Text = title;
        PreviousButton.IsVisible = NextButton.IsVisible = presentation;
        IsVisible = true;
    }
}
