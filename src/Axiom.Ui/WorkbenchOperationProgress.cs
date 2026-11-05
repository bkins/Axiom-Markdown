using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchOperationProgress : Border
{
    public ProgressBar Progress { get; } = new() { Width = 100, Height = 12, IsIndeterminate = true };
    public TextBlock Message { get; } = new() { VerticalAlignment = VerticalAlignment.Center };
    public Button CancelButton { get; } = new() { Content = "Cancel", IsVisible = false };

    public WorkbenchOperationProgress()
    {
        Padding = new Thickness(0, 3);
        IsVisible = false;
        AutomationProperties.SetName(Progress, "Operation progress");
        Child = new WrapPanel
                {
                    Orientation = Orientation.Horizontal
                  , Children    = { Progress, Message, CancelButton }
                };
    }

    public void Show(string message, double? percent, bool canCancel)
    {
        Message.Text = message;
        Progress.IsIndeterminate = percent is null;
        if (percent is not null) Progress.Value = Math.Clamp(percent.Value, 0, 100);
        CancelButton.IsVisible = canCancel;
        CancelButton.IsEnabled = canCancel;
        IsVisible = true;
    }

    public void Hide() => IsVisible = false;
}
