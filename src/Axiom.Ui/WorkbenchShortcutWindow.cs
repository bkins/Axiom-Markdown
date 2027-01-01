using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchShortcutWindow : Window
{
    private readonly IReadOnlyList<WorkbenchShortcutField> _fields;
    private readonly Dictionary<string, TextBox>           _entries = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, TextBox> Entries => _entries;
    public Func<IReadOnlyDictionary<string, string?>, object>? ApplySelection { get; set; }
    public TextBlock Validation { get; } = new() { TextWrapping = TextWrapping.Wrap };

    public WorkbenchShortcutWindow(IReadOnlyList<WorkbenchShortcutField> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        _fields               = fields;
        Title                 = "Keyboard shortcuts";
        Width                 = 760;
        Height                = 580;
        MinWidth              = 480;
        MinHeight             = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var rows = new StackPanel { Spacing = 8 };
        foreach (var field in fields)
        {
            var input = new TextBox
                        {
                            Text       = field.CurrentGesture ?? ""
                          , IsReadOnly = field.IsReadOnly
                        };
            AutomationProperties.SetName(input, field.Title + " shortcut");
            _entries.Add(field.Id, input);
            var label = new TextBlock
                        {
                            Text              = field.Title
                          , VerticalAlignment = VerticalAlignment.Center
                          , TextWrapping      = TextWrapping.Wrap
                        };
            var row = new Grid
                      {
                          ColumnDefinitions = new ColumnDefinitions("*,200")
                        , ColumnSpacing     = 12
                        , Children          = { label, input }
                      };
            Grid.SetColumn(input, 1);
            rows.Children.Add(row);
        }
        AutomationProperties.SetName(Validation, "Shortcut validation result");
        var apply = new Button
                    {
                        Content   = "Apply"
                      , IsDefault = true
                    };
        var cancel = new Button
                     {
                         Content  = "Cancel"
                       , IsCancel = true
                     };
        var reset = new Button { Content = "Reset defaults" };
        reset.Click += (_, _) => Reset();
        cancel.Click += (_, _) => Close(null);
        apply.Click += (_, _) => Apply();
        var guidance = new TextBlock
                       {
                           Text         = "Use Ctrl/Alt/Shift plus a letter, digit or F1–F12. Blank removes an application binding. Editing/navigation keys, menu access and Ctrl+Alt (AltGr) are reserved. Read-only entries retain their fixed bindings. Apply saves changes."
                         , TextWrapping = TextWrapping.Wrap
                       };
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 10
                        , Children    = { apply, reset, cancel }
                      };
        var scroll = new ScrollViewer { Content = rows };
        var layout = new Grid
                     {
                         RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto")
                       , RowSpacing     = 12
                       , Margin         = new Thickness(20)
                       , Children       = { guidance, scroll, Validation, buttons }
                     };
        Grid.SetRow(scroll, 1);
        Grid.SetRow(Validation, 2);
        Grid.SetRow(buttons, 3);
        Content = layout;
    }

    private void Reset()
    {
        foreach (var field in _fields)
        {
            _entries[field.Id].Text = field.DefaultGesture ?? "";
        }
        Validation.Text = "Defaults staged. Apply to save or Cancel to retain existing shortcuts.";
    }

    private void Apply()
    {
        try
        {
            var values = _entries.ToDictionary(entry => entry.Key
                                            , entry => string.IsNullOrWhiteSpace(entry.Value.Text) ? null : entry.Value.Text.Trim()
                                            , StringComparer.Ordinal);
            Close(ApplySelection?.Invoke(values) ?? values);
        }
        catch (ArgumentException error)
        {
            Validation.Text = error.Message;
        }
    }
}
