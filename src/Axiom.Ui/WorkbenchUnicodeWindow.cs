using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace Axiom.Ui;

public class WorkbenchUnicodeWindow : Window
{
    private readonly IReadOnlyList<string> _symbols;
    public TextBox Search { get; } = new()
    {
        Name            = "UnicodeSearch"
      , PlaceholderText = "Search by name or symbol"
    };
    public ListBox Choices { get; } = new() { Name = "UnicodeChoices" };
    public Button InsertButton { get; } = new() { Content = "Insert" };

    public WorkbenchUnicodeWindow(IReadOnlyList<string>? symbols = null)
    {
        _symbols = (symbols ?? WorkbenchUnicodeCatalog.Symbols).ToArray();
        if (_symbols.Any(symbol => string.IsNullOrWhiteSpace(symbol) || symbol.IndexOf(' ') < 1))
        {
            throw new ArgumentException("Symbols require a complete glyph followed by its searchable name.", nameof(symbols));
        }
        Title                 = "Insert symbol or emoji";
        Width                 = 440;
        Height                = 460;
        MinWidth              = 340;
        MinHeight             = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        AutomationProperties.SetName(Search, "Search Unicode symbols and emoji");
        AutomationProperties.SetName(Choices, "Matching Unicode symbols and emoji");
        Search.TextChanged += (_, _) => Filter();
        Choices.SelectionChanged += (_, _) => InsertButton.IsEnabled = Choices.SelectedItem is string;
        InsertButton.Click += (_, _) => Choose();
        var cancel = new Button { Content = "Cancel" };
        cancel.Click += (_, _) => Close(null);
        Choices.DoubleTapped += (_, _) => Choose();
        KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key == Key.Enter)
            {
                Choose();
                eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Escape)
            {
                Close(null);
                eventArgs.Handled = true;
            }
            else if (Search.IsKeyboardFocusWithin && (eventArgs.Key is Key.Down or Key.Up) && Choices.ItemCount > 0)
            {
                var direction = eventArgs.Key == Key.Down ? 1 : -1;
                Choices.SelectedIndex = Math.Clamp(Choices.SelectedIndex + direction, 0, Choices.ItemCount - 1);
                Choices.ScrollIntoView(Choices.SelectedItem!);
                eventArgs.Handled = true;
            }
        };
        Opened += (_, _) =>
        {
            Filter();
            Search.Focus();
        };
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 10
                        , Children    = { InsertButton, cancel }
                      };
        var layout = new Grid
                     {
                         Margin         = new Thickness(16)
                       , RowDefinitions = new RowDefinitions("Auto,*,Auto")
                       , Children       = { Search, Choices, buttons }
                     };
        Grid.SetRow(Choices, 1);
        Grid.SetRow(buttons, 2);
        Content = layout;
    }

    private void Filter()
    {
        Choices.ItemsSource = _symbols.Where(symbol => symbol.Contains(Search.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        Choices.SelectedIndex = Choices.ItemCount > 0 ? 0 : -1;
        InsertButton.IsEnabled = Choices.SelectedItem is string;
    }

    private void Choose()
    {
        if (Choices.SelectedItem is string symbol) Close(symbol[..symbol.IndexOf(' ')]);
    }
}
