using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchImportPreviewWindow : Window
{
    public TextBox Preview { get; }
    public TextBlock Warnings { get; }
    public Button OpenButton { get; }
    public Button CancelButton { get; }

    public WorkbenchImportPreviewWindow(string sourcePath, string markdown, IReadOnlyList<string> warnings)
    {
        Title                 = "Review converted Markdown";
        Width                 = 850;
        Height                = 650;
        MinWidth              = 540;
        MinHeight             = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        const int previewCharacters = 160000;
        var warningText = string.Join("\n", warnings.Select(warning => "• " + warning));
        if (markdown.Length > previewCharacters)
            warningText += "\n• Preview shows the first 160,000 characters. Opening uses the full converted document.";
        Warnings = new TextBlock { Text = warningText, TextWrapping = TextWrapping.Wrap };
        Preview = new TextBox
                  {
                      Text          = markdown[..Math.Min(markdown.Length, previewCharacters)]
                    , IsReadOnly    = true
                    , AcceptsReturn = true
                    , TextWrapping  = TextWrapping.Wrap
                    , FontFamily    = new FontFamily("Consolas")
                  };
        OpenButton = new Button { Content = "Open Markdown", IsDefault = true };
        CancelButton = new Button { Content = "Cancel", IsCancel = true };
        AutomationProperties.SetName(OpenButton, "Open converted Markdown as unsaved document");
        AutomationProperties.SetName(CancelButton, "Cancel document conversion preview");
        AutomationProperties.SetName(Preview, "Converted Markdown preview");
        var grid = new Grid
                   {
                       Margin         = new Thickness(18)
                     , RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto")
                     , RowSpacing     = 12
                   };
        grid.Children.Add(new TextBlock
                          {
                              Text         = $"{Path.GetFileName(sourcePath)} → Markdown\nReview the warnings and Markdown below. Open creates a new unsaved document; Save chooses its location."
                            , TextWrapping = TextWrapping.Wrap
                          });
        var warningView = new ScrollViewer { MaxHeight = 170, Content = Warnings };
        Grid.SetRow(warningView, 1);
        grid.Children.Add(warningView);
        Grid.SetRow(Preview, 2);
        grid.Children.Add(Preview);
        var actions = new StackPanel
                      {
                          Orientation         = Orientation.Horizontal
                        , Spacing             = 12
                        , HorizontalAlignment = HorizontalAlignment.Right
                        , Children = { OpenButton, CancelButton }
                      };
        Grid.SetRow(actions, 3);
        grid.Children.Add(actions);
        Content = grid;
        OpenButton.Click += (_, _) => Close(true);
        CancelButton.Click += (_, _) => Close(false);
    }
}
