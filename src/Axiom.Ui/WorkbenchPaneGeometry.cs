using Avalonia;
using Avalonia.Controls;

namespace Axiom.Ui;

public static class WorkbenchPaneGeometry
{
    public static double SidebarWidth(double preferred, double available)
    {
        available = double.IsFinite(available) ? Math.Max(620, available) : 620;
        preferred = double.IsFinite(preferred) ? preferred : 280;
        return Math.Clamp(preferred, 180, Math.Min(480, available * 0.32));
    }

    public static double ToolWidth(double preferred
                                 , double available
                                 , double sidebarWidth
                                 , double minimum = 260)
    {
        available = double.IsFinite(available) ? Math.Max(620, available) : 620;
        sidebarWidth = double.IsFinite(sidebarWidth) ? sidebarWidth : 280;
        preferred = double.IsFinite(preferred) ? preferred : 320;
        return Math.Clamp(preferred, minimum, Math.Min(480, Math.Max(minimum, available - sidebarWidth - 290)));
    }

    public static double HelpWidth(double preferred, double clientWidth)
    {
        preferred = double.IsFinite(preferred) ? preferred : 340;
        clientWidth = double.IsFinite(clientWidth) ? clientWidth : 1000;
        return Math.Clamp(preferred, 280, Math.Max(280, clientWidth - 550));
    }

    public static double SplitFraction(double editorWidth, double previewWidth, double fallback = 0.5)
    {
        if (!double.IsFinite(editorWidth) || !double.IsFinite(previewWidth) || editorWidth <= 0 || previewWidth <= 0)
        {
            return NormalizeFraction(fallback);
        }
        return NormalizeFraction(editorWidth / (editorWidth + previewWidth));
    }

    public static double NormalizeFraction(double fraction)
    {
        return double.IsFinite(fraction) ? Math.Clamp(fraction, 0.15, 0.85) : 0.5;
    }

    public static void ApplyEditorSplit(Grid   grid
                                      , bool   showEditor
                                      , bool   showPreview
                                      , double fraction)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (grid.ColumnDefinitions.Count != 3 || !showEditor && !showPreview) throw new ArgumentException("An editor/preview grid requires three columns and a visible document pane.", nameof(grid));
        fraction = NormalizeFraction(fraction);
        grid.ColumnDefinitions[0].Width = showEditor ? new GridLength(showPreview ? fraction : 1, GridUnitType.Star) : new GridLength(0);
        grid.ColumnDefinitions[1].Width = new GridLength(showEditor && showPreview ? 5 : 0);
        grid.ColumnDefinitions[2].Width = showPreview ? new GridLength(showEditor ? 1 - fraction : 1, GridUnitType.Star) : new GridLength(0);
    }

    public static void ApplyDocumentView(Grid                       grid
                                       , WorkbenchDocumentViewMode mode
                                       , double                    fraction)
    {
        var (showEditor, showPreview) = mode switch
        {
            WorkbenchDocumentViewMode.Split       => (true, true)
          , WorkbenchDocumentViewMode.EditorOnly  => (true, false)
          , WorkbenchDocumentViewMode.PreviewOnly => (false, true)
          , _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown document view mode.")
        };

        ApplyEditorSplit(grid, showEditor, showPreview, fraction);
    }

    public static ColumnDefinitions CopyColumns(ColumnDefinitions columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        var snapshot = new ColumnDefinitions();
        foreach (var column in columns)
        {
            snapshot.Add(new ColumnDefinition
            {
                Width    = column.Width
              , MinWidth = column.MinWidth
              , MaxWidth = column.MaxWidth
            });
        }
        return snapshot;
    }
}
