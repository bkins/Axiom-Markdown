namespace Axiom.Ui;

public sealed record WorkbenchMarkdownAction(string Kind, string Title)
{
    public string CommandId => "editor.format." + Kind.ToLowerInvariant();
}
