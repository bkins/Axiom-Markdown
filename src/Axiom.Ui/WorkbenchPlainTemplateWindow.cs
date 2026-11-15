using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchPlainTemplateWindow : Window
{
    private const int PreviewCharacterLimit = 160000;
    private readonly Func<string, string> _expand;

    public TextBox TitleField { get; } = new()
    {
        PlaceholderText = "Document title"
    };
    public TextBox Preview { get; } = new()
    {
        IsReadOnly    = true
      , AcceptsReturn = true
      , TextWrapping  = Avalonia.Media.TextWrapping.Wrap
    };
    public TextBlock Validation { get; } = new()
    {
        TextWrapping = Avalonia.Media.TextWrapping.Wrap
    };
    public Button CreateButton { get; } = new()
    {
        Content   = "Create unsaved document"
      , IsDefault = true
    };
    public Button CancelButton { get; } = new()
    {
        Content  = "Cancel"
      , IsCancel = true
    };
    public string ExpandedText { get; private set; } = string.Empty;

    public WorkbenchPlainTemplateWindow(string sourcePath
                                      , string template
                                      , string initialTitle
                                      , Func<string, string> expand)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(expand);
        _expand = expand;
        Title                 = "Create from Markdown template";
        Width                 = 820;
        Height                = 640;
        MinWidth              = 520;
        MinHeight             = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        TitleField.Text            = initialTitle;
        TitleField.PlaceholderText = "Enter a one-line title";
        TitleField.MaxLength       = 200;
        AutomationProperties.SetName(TitleField, "New document title");
        AutomationProperties.SetName(Preview, "Expanded plain template preview");
        AutomationProperties.SetName(CreateButton, "Create protected unsaved document from template");
        AutomationProperties.SetName(CancelButton, "Cancel plain-template creation");
        TitleField.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty) RefreshPreview();
        };
        CreateButton.Click += (_, _) => Close(true);
        CancelButton.Click += (_, _) => Close(false);

        var grid = new Grid
        {
            Margin         = new Thickness(18)
          , RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto")
          , RowSpacing     = 10
        };
        grid.Children.Add(new TextBlock
        {
            Text         = $"{Path.GetFileName(sourcePath)}\nThe template source is read-only. Review the expanded text; creating a document opens a protected unsaved buffer without enrolling it."
          , TextWrapping = Avalonia.Media.TextWrapping.Wrap
        });
        Grid.SetRow(TitleField, 1);
        grid.Children.Add(TitleField);
        Grid.SetRow(Validation, 2);
        grid.Children.Add(Validation);
        Grid.SetRow(Preview, 3);
        grid.Children.Add(Preview);
        var buttons = new StackPanel
        {
            Orientation         = Orientation.Horizontal
          , Spacing             = 10
          , HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right
          , Children            = { CreateButton, CancelButton }
        };
        Grid.SetRow(buttons, 4);
        grid.Children.Add(buttons);
        Content = grid;
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        var title = TitleField.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title) || title.Contains('\r') || title.Contains('\n') || title.Length > 200)
        {
            CreateButton.IsEnabled = false;
            Validation.Text        = "Enter a non-empty title on one line (up to 200 characters).";
            ExpandedText           = string.Empty;
            Preview.Text           = string.Empty;
            return;
        }

        try
        {
            ExpandedText = _expand(title);
            Preview.Text = ExpandedText[..Math.Min(ExpandedText.Length, PreviewCharacterLimit)];
            Validation.Text = ExpandedText.Length > PreviewCharacterLimit
                ? "Preview shows the first 160,000 characters. The complete expanded text will be opened."
                : "Review the expanded Markdown before creating the unsaved document.";
            CreateButton.IsEnabled = true;
        }
        catch (ArgumentException error)
        {
            ExpandedText           = string.Empty;
            Preview.Text           = string.Empty;
            Validation.Text        = error.Message;
            CreateButton.IsEnabled = false;
        }
    }
}
