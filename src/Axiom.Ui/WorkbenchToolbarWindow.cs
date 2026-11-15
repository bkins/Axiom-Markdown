using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchToolbarWindow : Window
{
    private readonly IReadOnlyList<WorkbenchToolbarCommand> _commands;
    private readonly List<string>                          _unavailableCommandIds = [];
    private readonly string                                 _defaultCommands;
    private readonly ComboBox                               _location;

    public ListBox Choices { get; }
    public ObservableCollection<WorkbenchToolbarChoice> Items { get; } = [];
    public WorkbenchToolbarPlacement Placement => (WorkbenchToolbarPlacement)_location.SelectedIndex;

    public WorkbenchToolbarWindow(IReadOnlyList<WorkbenchToolbarCommand> commands
                                , string                                defaultCommands
                                , string                                selectedCommands
                                , WorkbenchToolbarPlacement             placement = WorkbenchToolbarPlacement.Top
                                , IWorkbenchCommandSource?              commandSource = null)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands        = commandSource is null
                         ? commands
                         : commands.Where(command => commandSource.Find(command.Id) is not null).ToArray();
        _defaultCommands = defaultCommands;
        Title            = "Customize toolbar";
        Width            = 470;
        Height           = 550;
        MinWidth         = 400;
        MinHeight        = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _location = new ComboBox
                    {
                        ItemsSource   = new[] { "Top commands", "Side commands" }
                      , SelectedIndex = (int)placement
                    };
        AutomationProperties.SetName(_location, "Command placement");
        Load(selectedCommands);
        Choices = new ListBox
                  {
                      ItemsSource  = Items
                    , ItemTemplate = new FuncDataTemplate<WorkbenchToolbarChoice>((item, _) =>
                                     {
                                         if (item is null)
                                         {
                                             return new TextBlock();
                                         }
                                         var checkbox = new CheckBox { Content = item.Command.Title, IsChecked = item.Visible };
                                         checkbox.IsCheckedChanged += (_, _) => item.Visible = checkbox.IsChecked == true;
                                         return checkbox;
                                     })
                  };
        AutomationProperties.SetName(Choices, "Toolbar commands; check to show, select a row to reorder");
        var buttons = new WrapPanel();
        AddButton(buttons, "Move up", () => Move(-1));
        AddButton(buttons, "Move down", () => Move(1));
        AddButton(buttons, "Reset", Reset);
        AddButton(buttons, "Apply", () => Close(SelectedCommandIds()));
        AddButton(buttons, "Cancel", Close);
        KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key == Key.Escape)
            {
                eventArgs.Handled = true;
                Close();
            }
        };
        var info = new TextBlock
                   {
                       Text         = "Show or hide commands and change their order. The main menu stays available; hidden commands retain their other entry points and shortcuts."
                     , TextWrapping = TextWrapping.Wrap
                   };
        var grid = new Grid
                   {
                       Margin         = new Thickness(16)
                     , RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto")
                     , RowSpacing     = 10
                     , Children       = { info, _location, Choices, buttons }
                   };
        Grid.SetRow(_location, 1);
        Grid.SetRow(Choices, 2);
        Grid.SetRow(buttons, 3);
        Content = grid;
    }

    private void Load(string selectedCommands)
    {
        var selected = selectedCommands.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var orderedIds = selected.Concat(_commands.Select(command => command.Id)).Distinct(StringComparer.Ordinal);
        Items.Clear();
        _unavailableCommandIds.Clear();
        foreach (var commandId in orderedIds)
        {
            var command = _commands.FirstOrDefault(candidate => candidate.Id == commandId);
            if (command is not null)
            {
                Items.Add(new WorkbenchToolbarChoice(command, selected.Contains(commandId, StringComparer.Ordinal)));
            }
            else
            {
                _unavailableCommandIds.Add(commandId);
            }
        }
    }

    private string SelectedCommandIds()
    {
        return string.Join(',', _unavailableCommandIds.Concat(Items.Where(item => item.Visible)
                                                              .Select(item => item.Command.Id)));
    }

    private void Move(int direction)
    {
        var index = Choices.SelectedIndex;
        var target = index + direction;
        if (index < 0 || target < 0 || target >= Items.Count)
        {
            return;
        }
        Items.Move(index, target);
        Choices.SelectedIndex = target;
    }

    private void Reset()
    {
        Load(_defaultCommands);
        _location.SelectedIndex = 0;
    }

    private static void AddButton(Panel panel, string title, Action action)
    {
        var button = new Button { Content = title, Margin = new Thickness(0, 0, 8, 6) };
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }
}
