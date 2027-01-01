namespace Axiom.Ui;

public static class WorkbenchMarkdownActions
{
    public static IReadOnlyList<WorkbenchMarkdownAction> All { get; } = Array.AsReadOnly<WorkbenchMarkdownAction>(
    [
        new("Bold", "Bold")
      , new("Italic", "Italic")
      , new("Strikethrough", "Strikethrough")
      , new("InlineCode", "Inline code")
      , new("Link", "Link")
      , new("Paragraph", "Paragraph")
      , new("Heading1", "Heading 1")
      , new("Heading2", "Heading 2")
      , new("Heading3", "Heading 3")
      , new("UnorderedList", "Bulleted list")
      , new("OrderedList", "Numbered list")
      , new("TaskList", "Task list")
      , new("FencedCode", "Fenced code block")
      , new("Table", "Table")
      , new("HorizontalRule", "Horizontal rule")
      , new("Callout", "Callout")
      , new("HardBreak", "Hard line break")
    ]);
}
