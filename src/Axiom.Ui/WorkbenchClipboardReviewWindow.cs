using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchClipboardReviewWindow : Window
{
    public ListBox Choices { get; }
    public TextBox Preview { get; }
    public TextBlock Explanation { get; }
    public Button InsertButton { get; }
    public Button CancelButton { get; }

    public WorkbenchClipboardReviewWindow(IReadOnlyList<WorkbenchClipboardChoice> choices)
    {
        Title                 = "Review clipboard paste";
        Width                 = 720;
        Height                = 560;
        MinWidth              = 400;
        MinHeight             = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Choices = new ListBox { ItemsSource = choices, MaxHeight = 120 };
        Choices.ItemTemplate = new FuncDataTemplate<WorkbenchClipboardChoice>((choice, _) => new TextBlock { Text = choice?.Label });
        Preview = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        Explanation = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        InsertButton = new Button { Content = "Insert selected", IsEnabled = false };
        CancelButton = new Button { Content = "Cancel", IsDefault = true, IsCancel = true };
        Choices.SelectionChanged += (_, _) =>
        {
            var selected = Choices.SelectedItem as WorkbenchClipboardChoice;
            Preview.Text = selected?.Preview ?? "";
            Explanation.Text = selected?.Explanation ?? "";
            InsertButton.IsEnabled = selected is not null;
        };
        InsertButton.Click += (_, _) => Close((Choices.SelectedItem as WorkbenchClipboardChoice)?.Id);
        CancelButton.Click += (_, _) => Close(null);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { InsertButton, CancelButton } };
        var layout = new Grid { Margin = new Thickness(20), RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"), RowSpacing = 8 };
        layout.Children.Add(new TextBlock { Text = "Choose a clipboard format and review the result before inserting it." });
        layout.Children.Add(Choices);
        layout.Children.Add(Preview);
        layout.Children.Add(Explanation);
        layout.Children.Add(buttons);
        Grid.SetRow(Choices, 1);
        Grid.SetRow(Preview, 2);
        Grid.SetRow(Explanation, 3);
        Grid.SetRow(buttons, 4);
        Content = layout;
        Avalonia.Automation.AutomationProperties.SetName(Choices, "Available clipboard formats");
        Avalonia.Automation.AutomationProperties.SetName(Preview, "Clipboard paste preview");
        Opened += (_, _) => Choices.Focus();
    }
}
