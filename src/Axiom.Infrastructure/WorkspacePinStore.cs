using Axiom.Core;
using Microsoft.Data.Sqlite;

namespace Axiom.Infrastructure;

public sealed class WorkspacePinStore(AppDataPaths paths) : IWorkspacePinStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    private string ConnectionString
    {
        get
        {
            return new SqliteConnectionStringBuilder
                   {
                       DataSource = paths.DatabasePath
                     , Pooling    = false
                   }.ToString();
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        paths.EnsureCreated();
        await ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS WorkspacePins (
                WorkspaceRoot TEXT NOT NULL COLLATE NOCASE,
                RelativePath TEXT NOT NULL COLLATE NOCASE,
                PinnedUtc TEXT NOT NULL,
                PRIMARY KEY (WorkspaceRoot, RelativePath));
            """
                         , cancellationToken);
    }

    public async Task<IReadOnlyList<WorkspacePin>> GetPinsAsync(string            workspaceRoot
                                                              , CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var connection = new SqliteConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT RelativePath, PinnedUtc FROM WorkspacePins WHERE WorkspaceRoot=$root ORDER BY PinnedUtc, RelativePath";
            command.Parameters.AddWithValue("$root", NormalizeRoot(workspaceRoot));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var pins = new List<WorkspacePin>();
            while (await reader.ReadAsync(cancellationToken))
            {
                pins.Add(new WorkspacePin(reader.GetString(0), DateTimeOffset.Parse(reader.GetString(1))));
            }

            return pins;
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task AddPinAsync(string            workspaceRoot
                          , string            relativePath
                          , DateTimeOffset    pinnedUtc
                          , CancellationToken cancellationToken = default)
    {
        return ExecuteAsync("INSERT OR REPLACE INTO WorkspacePins(WorkspaceRoot, RelativePath, PinnedUtc) VALUES($root, $path, $pinned)"
                                                                , cancellationToken
                          , ("$root", NormalizeRoot(workspaceRoot))
                          , ("$path", NormalizeRelativePath(relativePath))
                          , ("$pinned", pinnedUtc.ToString("O")));
    }

    public Task RemovePinAsync(string            workspaceRoot
                             , string            relativePath
                             , CancellationToken cancellationToken = default)
    {
        return ExecuteAsync("DELETE FROM WorkspacePins WHERE WorkspaceRoot=$root AND RelativePath=$path"
                          , cancellationToken
                          , ("$root", NormalizeRoot(workspaceRoot))
                          , ("$path", NormalizeRelativePath(relativePath)));
    }

    private async Task ExecuteAsync(string                         sql
                                  , CancellationToken              cancellationToken
                           , params (string Name, object? Value)[] parameters)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var connection = new SqliteConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var parameter in parameters)
            {
                command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
            }

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static string NormalizeRoot(string workspaceRoot)
    {
        return WorkspaceService.NormalizeRootPath(workspaceRoot);
    }

    private static string NormalizeRelativePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        if (Path.IsPathRooted(relativePath) || relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains(".."))
        {
            throw new ArgumentOutOfRangeException(nameof(relativePath), "A pin must be a relative workspace path.");
        }

        return relativePath;
    }
}
