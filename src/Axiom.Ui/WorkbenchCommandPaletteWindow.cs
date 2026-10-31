using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchCommandPaletteWindow : Window
{
    private readonly IWorkbenchCommandSource                _source;
    private readonly IReadOnlyList<WorkbenchPaletteCommand> _commands;

    public TextBox Search { get; } = new() { PlaceholderText = "Search commands…" };
    public ListBox Results { get; } = new();
    public Button RunButton { get; } = new()
    {
        Content   = "Run"
      , IsDefault = true
    };
    public Button CancelButton { get; } = new()
    {
        Content  = "Cancel"
      , IsCancel = true
    };

    public WorkbenchCommandPaletteWindow(IWorkbenchCommandSource                   source
                                       , IReadOnlyList<WorkbenchPaletteCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(commands);
        _source               = source;
        _commands             = commands;
        Title                 = "Command palette";
        Width                 = 720;
        Height                = 480;
        MinWidth              = 420;
        MinHeight             = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        AutomationProperties.SetName(Search, "Search commands");
        AutomationProperties.SetName(Results, "Matching commands and availability");
        Results.ItemTemplate = new FuncDataTemplate<WorkbenchCommandPaletteEntry>((entry, _) =>
            new TextBlock
            {
                Text         = entry?.Display
              , TextWrapping = TextWrapping.Wrap
            });
        Search.TextChanged += (_, _) => Refresh();
        Results.SelectionChanged += (_, _) => RunButton.IsEnabled = Results.SelectedItem is WorkbenchCommandPaletteEntry { Enabled: true };
        RunButton.Click += (_, _) => RunSelection();
        CancelButton.Click += (_, _) => Close(null);
        Results.DoubleTapped += (_, _) => RunSelection();
        KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key == Key.Escape)
            {
                Close(null);
                eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Enter)
            {
                RunSelection();
                eventArgs.Handled = true;
            }
            else if (eventArgs.Key == Key.Down && Search.IsKeyboardFocusWithin)
            {
                Results.Focus();
                eventArgs.Handled = true;
            }
        };
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 10
                        , Children    = { RunButton, CancelButton }
                      };
        var layout = new Grid
                     {
                         RowDefinitions = new RowDefinitions("Auto,*,Auto")
                       , RowSpacing     = 12
                       , Margin         = new Thickness(20)
                       , Children       = { Search, Results, buttons }
                     };
        Grid.SetRow(Results, 1);
        Grid.SetRow(buttons, 2);
        Content = layout;
        Opened += (_, _) => Search.Focus();
        Refresh();
    }

    private void Refresh()
    {
        var query = Search.Text?.Trim() ?? "";
        Results.ItemsSource = _commands.Where(command => command.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                                                        || command.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
                                       .OrderBy(command => command.Title, StringComparer.OrdinalIgnoreCase)
                                       .Select(CreateEntry)
                                       .OfType<WorkbenchCommandPaletteEntry>()
                                       .ToArray();
        Results.SelectedIndex = Results.ItemCount > 0 ? 0 : -1;
        RunButton.IsEnabled = Results.SelectedItem is WorkbenchCommandPaletteEntry { Enabled: true };
    }

    private WorkbenchCommandPaletteEntry? CreateEntry(WorkbenchPaletteCommand command)
    {
        var backing = _source.Find(command.Id);
        if (backing is null)
        {
            return null;
        }
        var availability = backing.Availability();
        var display = command.Title + (command.Shortcut is null ? "" : " — " + command.Shortcut)
                      + (availability.Enabled ? "" : " — " + availability.Reason);
        return new WorkbenchCommandPaletteEntry(command.Id, display, availability.Enabled);
    }

    private void RunSelection()
    {
        if (Results.SelectedItem is not WorkbenchCommandPaletteEntry { Enabled: true } entry)
        {
            return;
        }
        if (_source.Find(entry.Id)?.Availability().Enabled != true)
        {
            Refresh();
            return;
        }
        Close(entry.Id);
    }
}
