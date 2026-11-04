using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace Axiom.Ui;

public sealed class WorkbenchCodeColorizer : DocumentColorizingTransformer
{
    public IReadOnlyList<WorkbenchCodeToken> Tokens { get; private set; } = [];
    public bool Dark { get; set; }

    public void Update(IReadOnlyList<WorkbenchCodeToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        Tokens = tokens.OrderBy(token => token.Offset).ToArray();
    }

    protected override void ColorizeLine(DocumentLine line)
    {
        var lower = 0;
        var upper = Tokens.Count;
        while (lower < upper)
        {
            var middle = lower + (upper - lower) / 2;
            if (Tokens[middle].Offset + Tokens[middle].Length <= line.Offset) lower = middle + 1;
            else upper = middle;
        }
        for (var index = lower; index < Tokens.Count; index++)
        {
            var token = Tokens[index];
            if (token.Offset >= line.EndOffset) break;
            if (token.Offset + token.Length <= line.Offset) continue;
            var colour = token.Kind switch
            {
                "keyword" => Dark ? "#C4B5FD" : "#6D28D9"
              , "string"  => Dark ? "#FCA5A5" : "#A32020"
              , "comment" => Dark ? "#86EFAC" : "#166534"
              , _         => Dark ? "#93C5FD" : "#1D4ED8"
            };
            var start = Math.Max(line.Offset, token.Offset);
            var end = Math.Min(line.EndOffset, token.Offset + token.Length);
            ChangeLinePart(start, end, element => element.TextRunProperties.SetForegroundBrush(new SolidColorBrush(Color.Parse(colour))));
        }
    }
}
