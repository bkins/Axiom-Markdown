using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchSettingsWindow : Window
{
    private readonly WrapPanel _actions = new();
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };
    private Action? _help;

    public WorkbenchAppearanceFields Fields { get; }
    public Button ApplyButton { get; }
    public StackPanel Body { get; } = new() { Spacing = 10 };
    public Func<WorkbenchAppearanceValues, object?>? ApplySelection { get; set; }
    public WorkbenchToolbarSettings? ToolbarSettings { get; private set; }
    public WorkbenchEditorFields? EditorFields { get; private set; }
    public WorkbenchPreviewFields? PreviewFields { get; private set; }
    public CheckBox? DensityField { get; private set; }

    public WorkbenchSettingsWindow(string                    title
                                 , WorkbenchAppearanceValues values
                                 , decimal                   minimumFontSize = 8
                                 , decimal                   maximumFontSize = 40)
    {
        Title                 = title;
        Width                 = 500;
        Height                = 540;
        MinWidth              = 400;
        MinHeight             = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Fields = new WorkbenchAppearanceFields(values, minimumFontSize, maximumFontSize);
        Body.Children.Add(Fields);
        AutomationProperties.SetName(_message, "Settings validation message");
        ApplyButton = AddAction("Apply", Apply);
        AddAction("Cancel", Close).IsCancel = true;
        var content = new StackPanel
                      {
                          Margin   = new Thickness(20)
                        , Spacing  = 10
                        , Children = { Body, _message, _actions }
                      };
        Content = new ScrollViewer { Content = content };
        KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key == Key.Escape)
            {
                eventArgs.Handled = true;
                Close();
            }
            else if (eventArgs.Key == Key.F1 && _help is not null)
            {
                eventArgs.Handled = true;
                _help();
            }
        };
    }

    public Button AddAction(string label, Action action)
    {
        var button = new Button
                     {
                         Content = label
                       , Margin  = new Thickness(0, 0, 8, 6)
                     };
        button.Click += (_, _) => action();
        _actions.Children.Add(button);
        return button;
    }

    public void AddHelp(Action help)
    {
        _help = help;
        AddAction("Help / F1", help);
    }

    public void ConfigureEditor(WorkbenchEditorValues values)
    {
        if (EditorFields is not null) throw new InvalidOperationException("Editor settings are already configured.");
        EditorFields = new WorkbenchEditorFields(values);
        Body.Children.Add(EditorFields);
    }

    public void ConfigureEditorReset(decimal                 fontSize
                                   , bool                    wordWrap
                                   , WorkbenchEditorValues   values
                                   , Action?                 resetHostEditor = null
                                   , WorkbenchPreviewValues? previewValues = null)
    {
        AddAction("Reset editor defaults", () =>
        {
            Fields.FontSize.Value     = fontSize;
            Fields.WordWrap.IsChecked = wordWrap;
            EditorFields?.SetValues(values);
            if (previewValues is not null) PreviewFields?.SetValues(previewValues);
            resetHostEditor?.Invoke();
        });
    }

    public void ConfigurePreview(WorkbenchPreviewValues values)
    {
        if (PreviewFields is not null) throw new InvalidOperationException("Preview settings are already configured.");
        PreviewFields = new WorkbenchPreviewFields(values);
        Body.Children.Add(PreviewFields);
    }

    public CheckBox ConfigureDensity(bool compact)
    {
        if (DensityField is not null) throw new InvalidOperationException("Workbench density is already configured.");
        DensityField = new CheckBox { Content = "Compact workbench spacing", IsChecked = compact };
        AutomationProperties.SetName(DensityField, "Compact workbench spacing");
        Body.Children.Add(DensityField);
        return DensityField;
    }

    public void ConfigureToolbar(IReadOnlyList<WorkbenchToolbarCommand> commands
                               , string                                defaultCommands
                               , WorkbenchToolbarSettings              current
                               , IWorkbenchCommandSource?               commandSource = null)
    {
        ToolbarSettings = current;
        var button = new Button { Content = "Customize toolbar visibility and order…" };
        button.Click += async (_, _) =>
        {
            var selection = ToolbarSettings!;
            var dialog = new WorkbenchToolbarWindow(commands, defaultCommands, selection.Commands, selection.Placement, commandSource)
                         {
                             RequestedThemeVariant = RequestedThemeVariant
                         };
            var choice = await dialog.ShowDialog<string?>(this);
            if (choice is not null)
            {
                ToolbarSettings = new WorkbenchToolbarSettings(choice, dialog.Placement);
            }
        };
        Body.Children.Add(button);
    }

    private void Apply()
    {
        try
        {
            var values = Fields.Read();
            Close(ApplySelection is null ? values : ApplySelection(values));
        }
        catch (ArgumentException exception)
        {
            _message.Text = exception.Message;
        }
    }
}
