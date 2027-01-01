using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchStatusBar : Border
{
    public WorkbenchStatusBar()
    {
        Padding         = new Thickness(8, 5);
        BorderThickness = new Thickness(0, 1, 0, 0);
    }

    public void Compose(Control                 message
                      , IReadOnlyList<Control>  indicators
                      , IReadOnlyList<Control>  details
                      , Control                 identity
                      , IReadOnlyList<Control>? activities = null)
    {
        var layout = new Grid
                     {
                         RowDefinitions    = new RowDefinitions("Auto,Auto,Auto")
                       , ColumnDefinitions = new ColumnDefinitions("*,Auto")
                     };
        var activityRegion = new StackPanel();
        AddAll(activityRegion.Children, activities ?? []);
        Grid.SetColumnSpan(activityRegion, 2);
        layout.Children.Add(activityRegion);
        Add(layout, message, 1, 0);
        var indicatorRegion = new StackPanel
                              {
                                  Orientation = Orientation.Horizontal
                                , Spacing     = 8
                              };
        AddAll(indicatorRegion.Children, indicators);
        Add(layout, indicatorRegion, 1, 1);
        var detailRegion = new WrapPanel();
        AddAll(detailRegion.Children, details);
        Add(layout, detailRegion, 2, 0);
        Add(layout, identity, 2, 1);
        Child = layout;
    }

    public void ApplyPalette(WorkbenchPalette palette)
    {
        Background  = palette.Page;
        BorderBrush = palette.Border;
    }

    private static void AddAll(Controls destination, IEnumerable<Control> contributions)
    {
        foreach (var contribution in contributions)
        {
            if (contribution.Parent is Panel panel)
            {
                panel.Children.Remove(contribution);
            }
            destination.Add(contribution);
        }
    }

    private static void Add(Grid layout, Control content, int row, int column)
    {
        if (content.Parent is Panel panel)
        {
            panel.Children.Remove(content);
        }
        Grid.SetRow(content, row);
        Grid.SetColumn(content, column);
        Grid.SetColumnSpan(content, 1);
        layout.Children.Add(content);
    }
}
