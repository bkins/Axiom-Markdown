using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchMenuBuilder
{
    private readonly WorkbenchCommandPresenter _presenter;

    public WorkbenchMenuBuilder(IWorkbenchCommandSource commands)
    {
        _presenter = new WorkbenchCommandPresenter(commands);
    }

    public bool AddAction(MenuItem group, string commandId)
    {
        var item = _presenter.CreateMenuItem(commandId);
        if (item is null)
        {
            return false;
        }
        group.Items.Add(item);
        return true;
    }

    public void Refresh() => _presenter.Refresh();
}
