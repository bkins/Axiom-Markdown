using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchRecentWindow<TValue> : Window where TValue : class
{
    private readonly Func<string?, Task<IReadOnlyList<WorkbenchRecentItem<TValue>>>> _forget;
    private readonly Button _open = new()
    {
        Content   = "Open"
      , IsDefault = true
    };
    private readonly Button _remove = new() { Content = "Remove selected" };
    private readonly Button _clear = new() { Content = "Clear history" };
    private bool _updating;

    public ListBox Documents { get; } = new();
    public TextBlock Message { get; } = new()
    {
        Text         = "Open reuses existing tabs. Remove and Clear history forget entries without changing documents."
      , TextWrapping = TextWrapping.Wrap
    };

    public WorkbenchRecentWindow(IReadOnlyList<WorkbenchRecentItem<TValue>>                        documents
                               , Func<string?, Task<IReadOnlyList<WorkbenchRecentItem<TValue>>>> forget
                               , Action?                                                         help = null)
    {
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(forget);
        _forget               = forget;
        Title                 = "Recent documents";
        Width                 = 720;
        Height                = 430;
        MinWidth              = 420;
        MinHeight             = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        AutomationProperties.SetName(Documents, "Recent document paths");
        AutomationProperties.SetName(Message, "Recent history status");
        Documents.ItemsSource = documents;
        Documents.ItemTemplate = new FuncDataTemplate<WorkbenchRecentItem<TValue>>((entry, _) => new TextBlock
        {
            Text         = entry?.Label
          , TextWrapping = TextWrapping.Wrap
        });
        Documents.SelectionChanged += (_, _) => UpdateButtons();
        _open.Click += (_, _) =>
        {
            if (!_updating && Documents.SelectedItem is WorkbenchRecentItem<TValue> entry) Close(entry.Value);
        };
        _remove.Click += async (_, _) =>
        {
            if (Documents.SelectedItem is WorkbenchRecentItem<TValue> entry) await ForgetAsync(entry.Key);
        };
        _clear.Click += async (_, _) => await ForgetAsync(null);
        var cancel = new Button
                     {
                         Content  = "Cancel"
                       , IsCancel = true
                     };
        cancel.Click += (_, _) => Close(null);
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 8
                        , Children    = { _open, _remove, _clear, cancel }
                      };
        if (help is not null)
        {
            var helpButton = new Button { Content = "Help" };
            helpButton.Click += (_, _) => help();
            buttons.Children.Add(helpButton);
        }
        var layout = new DockPanel
                     {
                         Margin   = new Thickness(16)
                       , Children = { Message, buttons, Documents }
                     };
        DockPanel.SetDock(Message, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        Content = layout;
        UpdateButtons();
    }

    private async Task ForgetAsync(string? key)
    {
        if (_updating) return;
        _updating = true;
        UpdateButtons();
        try
        {
            Documents.ItemsSource = await _forget(key);
            Documents.SelectedItem = null;
            Message.Text = key is null ? "History cleared; document files and open tabs retained." : "History entry removed; document file and open tabs retained.";
        }
        catch (Exception error)
        {
            Message.Text = "History update failed: " + error.Message;
        }
        finally
        {
            _updating = false;
            UpdateButtons();
        }
    }

    private void UpdateButtons()
    {
        var selected = Documents.SelectedItem is WorkbenchRecentItem<TValue>;
        _open.IsEnabled   = !_updating && selected;
        _remove.IsEnabled = !_updating && selected;
        _clear.IsEnabled  = !_updating && Documents.ItemCount > 0;
    }
}
