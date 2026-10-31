namespace Axiom.Ui;

public sealed class WorkbenchCommandSource(Func<string, WorkbenchCommand?> find) : IWorkbenchCommandSource
{
    public WorkbenchCommand? Find(string id) => find(id);

    public async Task<bool> ExecuteAsync(string id)
    {
        var command = Find(id);
        if (command is null || !command.Availability().Enabled)
        {
            return false;
        }
        await command.Execute();
        return true;
    }
}
