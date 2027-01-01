using Avalonia;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace Axiom.Ui;

public sealed class WorkbenchSpellingUnderline : IBackgroundRenderer
{
    public KnownLayer Layer => KnownLayer.Selection;
    public IReadOnlyList<WorkbenchTextRange> Ranges { get; set; } = [];

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (!textView.VisualLinesValid) return;
        var pen = new Pen(new SolidColorBrush(Color.Parse("#D66060")), 1.5);
        foreach (var range in Ranges)
        {
            if (range.Offset < 0 || range.Length <= 0 || range.Offset > textView.Document.TextLength - range.Length) continue;
            var segment = new SimpleSegment(range.Offset, range.Length);
            foreach (var rectangle in BackgroundGeometryBuilder.GetRectsForSegment(textView, segment))
            {
                drawingContext.DrawLine(pen, new Point(rectangle.Left, rectangle.Bottom - 1), new Point(rectangle.Right, rectangle.Bottom - 1));
            }
        }
    }
}
