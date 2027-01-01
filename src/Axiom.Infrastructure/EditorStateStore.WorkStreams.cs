using System.Text.Json;
using Axiom.Core;
using Microsoft.Data.Sqlite;

namespace Axiom.Infrastructure;

public sealed partial class EditorStateStore
{
    public async Task<WorkspaceWorkStreams?> LoadWorkStreamsAsync(string root, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var connection = new SqliteConnection(ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT Arrangement FROM WorkStreams WHERE WorkspaceRoot=$root";
            command.Parameters.AddWithValue("$root", WorkspaceKey(root));
            if (await command.ExecuteScalarAsync(cancellationToken) is not string json) return null;

            try
            {
                var arrangement = JsonSerializer.Deserialize<WorkspaceWorkStreams>(json)
                                  ?? throw new InvalidDataException("The saved work-stream arrangement is empty.");
                arrangement.Validate();
                return arrangement;
            }
            catch (Exception error) when (error is InvalidDataException or JsonException)
            {
                throw new WorkspaceArrangementException("Saved work-stream data is unreadable and was retained.", error);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task SaveWorkStreamsAsync(string root, WorkspaceWorkStreams arrangement, CancellationToken cancellationToken)
    {
        arrangement.Validate();
        return ExecuteAsync("""
            INSERT INTO WorkStreams(WorkspaceRoot, Arrangement) VALUES($root, $arrangement)
            ON CONFLICT(WorkspaceRoot) DO UPDATE SET Arrangement=excluded.Arrangement
            """
                          , cancellationToken
                          , ("$root", WorkspaceKey(root))
                          , ("$arrangement", JsonSerializer.Serialize(arrangement)));
    }

    private static string WorkspaceKey(string root)
    {
        var normalized = WorkspaceService.NormalizeRootPath(root);
        return OperatingSystem.IsWindows() ? normalized.ToUpperInvariant() : normalized;
    }
}
