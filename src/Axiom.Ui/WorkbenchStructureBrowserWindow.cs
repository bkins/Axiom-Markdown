using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public class WorkbenchStructureBrowserWindow<TNode> : Window where TNode : class
{
    public ListBox Nodes { get; }
    public Button NavigateButton { get; }
    public Button CloseButton { get; }

    public WorkbenchStructureBrowserWindow(IReadOnlyList<TNode>               nodes
                                         , Func<TNode, WorkbenchStructureRow> describe)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(describe);
        Title                 = "Document structure";
        Width                 = 800;
        Height                = 600;
        MinWidth              = 480;
        MinHeight             = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Nodes = new ListBox { ItemsSource = nodes };
        Nodes.ItemTemplate = new FuncDataTemplate<TNode>((node, _) => new TextBlock
        {
            Text         = node is null ? "" : describe(node).DisplayText
          , TextWrapping = TextWrapping.Wrap
        });
        Avalonia.Automation.AutomationProperties.SetName(Nodes, "Structured Markdown nodes with exact source positions");
        NavigateButton = new Button { Content = "Show source", IsEnabled = false, IsDefault = true };
        CloseButton    = new Button { Content = "Close", IsCancel = true };
        Nodes.SelectionChanged += (_, _) => NavigateButton.IsEnabled = Nodes.SelectedItem is TNode;
        NavigateButton.Click += (_, _) => Close(Nodes.SelectedItem as TNode);
        CloseButton.Click += (_, _) => Close(null);
        var grid = new Grid
                   {
                       Margin         = new Thickness(20)
                     , RowDefinitions = new RowDefinitions("Auto,*,Auto")
                     , RowSpacing     = 12
                   };
        grid.Children.Add(new TextBlock
        {
            Text         = "Read-only headings, sections, tasks, links, code and tables from the current buffer. Choose Show source to select the exact source range."
          , TextWrapping = TextWrapping.Wrap
        });
        grid.Children.Add(Nodes);
        var buttons = new StackPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Spacing     = 8
                        , Children    = { NavigateButton, CloseButton }
                      };
        grid.Children.Add(buttons);
        Grid.SetRow(Nodes, 1);
        Grid.SetRow(buttons, 2);
        Content = grid;
        Opened += (_, _) => Nodes.Focus();
    }
}
