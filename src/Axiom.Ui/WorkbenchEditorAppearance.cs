using Avalonia.Controls.Primitives;
using Avalonia.Media;
using AvaloniaEdit;

namespace Axiom.Ui;

public static class WorkbenchEditorAppearance
{
    public static void Apply(TextEditor            editor
                           , double                fontSize
                           , bool                  wordWrap
                           , WorkbenchEditorValues values)
    {
        editor.FontSize                      = fontSize;
        editor.WordWrap                      = wordWrap;
        editor.HorizontalScrollBarVisibility = wordWrap ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        editor.Options.IndentationSize       = values.TabWidth;
        editor.Options.HighlightCurrentLine  = values.HighlightCurrentLine;
        editor.Options.ShowSpaces            = values.ShowNonPrintingCharacters;
        editor.Options.ShowTabs              = values.ShowNonPrintingCharacters;
        var view = editor.TextArea.TextView;
        var marker = view.ElementGenerators.OfType<WorkbenchEndOfLineElementGenerator>().SingleOrDefault();
        if (marker is null)
        {
            marker = new WorkbenchEndOfLineElementGenerator();
            view.ElementGenerators.Add(marker);
        }
        marker.Enabled             = values.ShowNonPrintingCharacters;
        view.CurrentLineBackground = new SolidColorBrush(Color.Parse("#187B9BD1"));
        view.CurrentLineBorder     = null;
        view.Redraw();
    }
}
