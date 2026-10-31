namespace Axiom.Ui;

public sealed class WorkbenchToolbarChoice(WorkbenchToolbarCommand command, bool visible)
{
    public WorkbenchToolbarCommand Command { get; } = command;
    public bool Visible { get; set; } = visible;
}
