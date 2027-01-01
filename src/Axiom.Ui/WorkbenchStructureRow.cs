namespace Axiom.Ui;

public sealed record WorkbenchStructureRow(string Kind
                                         , string Text
                                         , int    LineNumber
                                         , int    ColumnNumber
                                         , int    Length
                                         , bool?  Checked = null)
{
    public string DisplayText
    {
        get
        {
            var checkbox = Checked is { } complete ? complete ? "[x] " : "[ ] " : "";
            return $"{Kind} · line {LineNumber}, column {ColumnNumber} · {Length:N0} characters\n{checkbox}{Text[..Math.Min(Text.Length, 160)]}";
        }
    }
}
