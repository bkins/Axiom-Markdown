using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchUpdateSettingsWindow : Window
{
    public ComboBox ChannelField { get; } = new() { ItemsSource = new[] { "Stable", "Preview" } };
    public CheckBox AutomaticField { get; } = new() { Content = "Check at startup and periodically" };
    public Button ApplyButton { get; } = new() { Content = "Apply", IsDefault = true };
    public Button CancelButton { get; } = new() { Content = "Cancel", IsCancel = true };

    public WorkbenchUpdateSettingsWindow(WorkbenchUpdateSettings settings)
    {
        Title = "Update settings";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ChannelField.SelectedIndex = settings.Channel.Equals("preview", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        AutomaticField.IsChecked = settings.AutomaticChecks;
        ApplyButton.Click += (_, _) => Close(new WorkbenchUpdateSettings(ChannelField.SelectedIndex == 1 ? "preview" : "stable", AutomaticField.IsChecked == true));
        CancelButton.Click += (_, _) => Close(null);
        Content = new StackPanel
                  {
                      Margin  = new Thickness(20)
                    , Spacing = 10
                    , Children =
                      {
                          new TextBlock { Text = "Release channel", FontWeight = FontWeight.SemiBold }
                        , ChannelField
                        , new TextBlock { Text = "Stable receives accepted releases; Preview receives test builds. Switching channels does not downgrade the application.", TextWrapping = TextWrapping.Wrap }
                        , AutomaticField
                        , new TextBlock { Text = "Installing an update still requires your confirmation.", TextWrapping = TextWrapping.Wrap }
                        , new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { ApplyButton, CancelButton } }
                      }
                  };
    }
}
