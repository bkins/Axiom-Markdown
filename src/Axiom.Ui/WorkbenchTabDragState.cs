namespace Axiom.Ui;

public sealed class WorkbenchTabDragState<TTab> where TTab : class
{
    public WorkbenchTabDragSession<TTab>? Active { get; private set; }

    public WorkbenchTabDragSession<TTab> Begin(TTab source, object? context)
    {
        ArgumentNullException.ThrowIfNull(source);
        return Active = new WorkbenchTabDragSession<TTab>(Guid.NewGuid().ToString("N"), source, context);
    }

    public bool CanDrop(string? token, TTab target, bool canChange, Func<TTab, bool> isOpen)
    {
        return canChange && Active is { } active && token == active.Token && isOpen(active.Source) && isOpen(target);
    }

    public void End()
    {
        Active = null;
    }
}
