using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace Axiom.Ui;

public static class WorkbenchOutlinePresentation
{
    public static void Apply<THeading>(ListBox                list
                                     , Func<THeading, string> text
                                     , Func<THeading, int>    level) where THeading : class
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(level);
        list.ItemTemplate = new FuncDataTemplate<THeading>((heading, _) =>
        {
            if (heading is null) return new TextBlock();
            var depth = Math.Clamp(level(heading), 1, 6);
            var row = new Grid
                      {
                          ColumnDefinitions = new ColumnDefinitions("32,*")
                        , Margin            = new Thickness((depth - 1) * 12, 3, 0, 3)
                      };
            var marker = new TextBlock { Text = "H" + depth, Opacity = 0.65 };
            var label = new TextBlock { Text = text(heading), TextTrimming = TextTrimming.CharacterEllipsis };
            row.Children.Add(marker);
            row.Children.Add(label);
            Grid.SetColumn(label, 1);
            return row;
        });
        Avalonia.Automation.AutomationProperties.SetName(list, "Document outline");
    }
}
