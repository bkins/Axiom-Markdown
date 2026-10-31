namespace Axiom.Ui;

public sealed class WorkbenchCommandRegistry : IWorkbenchCommandSource
{
    private readonly HashSet<string>                        _capabilities;
    private readonly Dictionary<string, WorkbenchCommand>   _commands = new(StringComparer.Ordinal);

    public IReadOnlyList<WorkbenchCommand> Commands => _commands.Values.ToArray();

    public WorkbenchCommandRegistry(IEnumerable<string> capabilities)
    {
        ArgumentNullException.ThrowIfNull(capabilities);
        _capabilities = new HashSet<string>(capabilities, StringComparer.Ordinal);
    }

    public bool Register(WorkbenchCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Title);
        ArgumentNullException.ThrowIfNull(command.Execute);
        ArgumentNullException.ThrowIfNull(command.Availability);

        if (command.RequiredCapability is { } capability && !_capabilities.Contains(capability))
        {
            return false;
        }

        if (!_commands.TryAdd(command.Id, command))
        {
            throw new ArgumentException($"Command '{command.Id}' is already registered.", nameof(command));
        }

        return true;
    }

    public WorkbenchCommand? Find(string id)
    {
        return _commands.GetValueOrDefault(id);
    }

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
