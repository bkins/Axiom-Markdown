using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;

namespace Axiom.Ui;

public class WorkbenchDocumentChoiceWindow : Window
{
    public ListBox Candidates { get; }
    public Button OpenButton { get; }
    public Button CancelButton { get; }

    public WorkbenchDocumentChoiceWindow(string root, IReadOnlyList<string> candidates)
    {
        Title                 = "Choose wiki target";
        Width                 = 600;
        Height                = 420;
        MinWidth              = 360;
        MinHeight             = 240;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Candidates = new ListBox { ItemsSource = candidates };
        Candidates.ItemTemplate = new FuncDataTemplate<string>((path, _) => new TextBlock
        {
            Text = path is null ? "" : Path.GetRelativePath(root, path)
        });
        OpenButton   = new Button { Content = "Open selected", IsEnabled = false, IsDefault = true };
        CancelButton = new Button { Content = "Cancel", IsCancel = true };
        Candidates.SelectionChanged += (_, _) => OpenButton.IsEnabled = Candidates.SelectedItem is string;
        OpenButton.Click += (_, _) => Close(Candidates.SelectedItem as string);
        CancelButton.Click += (_, _) => Close(null);
        var grid = new Grid
                   {
                       Margin         = new Thickness(20)
                     , RowDefinitions = new RowDefinitions("Auto,*,Auto")
                     , RowSpacing     = 12
                   };
        var instruction = new TextBlock
                          {
                              Text         = "Several documents match. Choose explicitly; no target is selected automatically."
                            , TextWrapping = Avalonia.Media.TextWrapping.Wrap
                          };
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 8
                        , Children    = { OpenButton, CancelButton }
                      };
        grid.Children.Add(instruction);
        grid.Children.Add(Candidates);
        grid.Children.Add(buttons);
        Grid.SetRow(Candidates, 1);
        Grid.SetRow(buttons, 2);
        Content = grid;
        Avalonia.Automation.AutomationProperties.SetName(Candidates, "Matching wiki documents");
        Opened += (_, _) => Candidates.Focus();
    }
}
