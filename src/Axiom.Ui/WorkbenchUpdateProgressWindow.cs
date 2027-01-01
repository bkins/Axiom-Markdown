using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchUpdateProgressWindow : Window
{
    public TextBlock Message { get; } = new() { TextWrapping = TextWrapping.Wrap };
    public ProgressBar Progress { get; } = new() { IsIndeterminate = true };
    public Button CancelButton { get; } = new() { Content = "Cancel", IsCancel = true };
    public bool WasClosed { get; private set; }

    public WorkbenchUpdateProgressWindow(Action cancel, string title, string message)
    {
        ArgumentNullException.ThrowIfNull(cancel);
        Title = title;
        Message.Text = message;
        Width = 480;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        CancelButton.Click += (_, _) =>
        {
            cancel();
            CancelButton.IsEnabled = false;
        };
        Closing += (_, _) => cancel();
        Closed += (_, _) => WasClosed = true;
        Content = new StackPanel
                  {
                      Margin   = new Thickness(20)
                    , Spacing  = 12
                    , Children = { Message, Progress, CancelButton }
                  };
    }

    public void SetProgress(string message, int? percentage)
    {
        Message.Text = message;
        Progress.IsIndeterminate = percentage is null;
        Progress.Value = Math.Clamp(percentage ?? 0, 0, 100);
    }
}
