namespace Axiom.Ui;

public interface IWorkbenchCommandSource
{
    WorkbenchCommand? Find(string id);
    Task<bool> ExecuteAsync(string id);
}
