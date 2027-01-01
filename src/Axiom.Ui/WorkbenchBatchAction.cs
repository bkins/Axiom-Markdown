namespace Axiom.Ui;

public sealed record WorkbenchBatchAction(string Kind)
{
    public string CommandId => "workspace.batch." + Kind.ToLowerInvariant();
}
