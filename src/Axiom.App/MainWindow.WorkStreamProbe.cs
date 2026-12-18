using System.Text.Json;
using Axiom.Core;
using Microsoft.Data.Sqlite;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task VerifyWorkStreamsAsync(string evidence)
    {
        try
        {
            var workspace = Directory.CreateDirectory(Path.Combine(evidence, "workspace")).FullName;
            var outside = Path.Combine(evidence, "external.md");
            var source = Path.Combine(workspace, "source.md");
            var second = Path.Combine(workspace, "second.md");
            await File.WriteAllTextAsync(source, "# saved");
            await File.WriteAllTextAsync(second, "# second");
            await File.WriteAllTextAsync(outside, "# external");
            await SetFolderAsync(workspace);
            await OpenAsync(source);
            var original = Current!;
            original.Editor.Text = "# updated";
            await OpenAsync(outside);
            var external = Current!;
            var general = CaptureWorkStream();
            var other = new WorkStream(Guid.NewGuid(), "Evaluations", ["second.md", "missing.md"], "second.md");
            await ApplyWorkStreamAsync(general with { Streams = [..general.Streams, other], ActiveId = other.Id });
            RequireWorkStream(_items.Contains(external) && !_items.Contains(original), "Switch did not project the expected tabs.");
            RequireWorkStream(_workStreamSelector.Items.OfType<string>().Any(label => label == "General (Unsaved edits)"), "Hidden draft indicator missing.");
            RequireWorkStream(_status.Text?.Contains("missing.md", StringComparison.Ordinal) == true, "Missing entry was not reported.");

            await OpenAsync(source);
            RequireWorkStream(ReferenceEquals(Current, original) && original.Editor.Text == "# updated", "Shared document did not reuse its draft.");
            await NewAsync();
            var untitled = Current!;
            untitled.Editor.Text = "# untitled draft";
            var evaluations = CaptureWorkStream();
            await VerifyFailedWorkStreamCommitAsync(evaluations, untitled);
            await ApplyWorkStreamAsync(evaluations with { ActiveId = evaluations.GeneralId });
            RequireWorkStream(!_items.Contains(untitled) && Documents.Contains(untitled), "Untitled draft did not stay in the background.");
            var stored = await _state.LoadWorkStreamsAsync(workspace, _lifetime.Token);
            var drafts = await _state.GetRecoverableDraftsAsync();
            RequireWorkStream(stored?.ActiveId == evaluations.GeneralId && drafts.Any(draft => draft.DraftKey == untitled.Session.DraftKey
                                                                                              && draft.Text == "# untitled draft"),
                              "The arrangement or protected draft was not persisted.");

            var current = CaptureWorkStream();
            var removed = current.Streams.Single(stream => stream.Id == other.Id);
            await ApplyWorkStreamAsync(RemoveWorkStream(current, removed));
            RequireWorkStream(_items.Contains(untitled) && untitled.Editor.Text == "# untitled draft", "General did not receive the live draft.");
            RequireWorkStream(await File.ReadAllTextAsync(source) == "# saved", "Switch or delete altered saved Markdown.");
            RequireWorkStream(await File.ReadAllTextAsync(second) == "# second", "Stream deletion removed or altered a file.");

            var another = Directory.CreateDirectory(Path.Combine(evidence, "another")).FullName;
            await SetFolderAsync(another);
            RequireWorkStream(_workStreams?.Streams.Length == 1 && !_items.Contains(untitled), "Work-streams crossed workspace roots.");
            await SetFolderAsync(workspace);
            RequireWorkStream(_items.Contains(untitled) && _items.Contains(original), "Returning to the workspace did not restore its own live drafts.");
            await File.WriteAllTextAsync(Path.Combine(evidence, "result.json"), JsonSerializer.Serialize(new
            {
                BackgroundDraft = true
              , SharedEditor = true
              , UntitledRecovery = true
              , GeneralTransfer = true
              , ExternalTab = true
              , MissingReference = true
              , WorkspaceIsolation = true
              , SavedBytesPreserved = true
              , FailedCommitRetainsCurrentView = true
            }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(Path.Combine(evidence, "failure.txt"), error.ToString());
        }
        finally
        {
            CloseForReview();
        }
    }

    private async Task VerifyFailedWorkStreamCommitAsync(WorkspaceWorkStreams current, EditorTab draft)
    {
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _paths.DatabasePath
        }.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TRIGGER FailWorkStreamUpdate BEFORE UPDATE ON WorkStreams
            BEGIN
              SELECT RAISE(ABORT, 'Probe rejects arrangement update');
            END;
            """;
        await command.ExecuteNonQueryAsync();
        try
        {
            try
            {
                await ApplyWorkStreamAsync(current with { ActiveId = current.GeneralId });
                throw new InvalidOperationException("The injected commit failure did not occur.");
            }
            catch (SqliteException error) when (error.Message.Contains("Probe rejects arrangement update", StringComparison.Ordinal))
            {
                RequireWorkStream(_workStreams?.ActiveId == current.ActiveId && ReferenceEquals(Current, draft)
                                  && draft.Editor.Text == "# untitled draft", "Failed commit changed the current arrangement.");
            }
        }
        finally
        {
            command.CommandText = "DROP TRIGGER FailWorkStreamUpdate";
            await command.ExecuteNonQueryAsync();
        }
    }

    private static void RequireWorkStream(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
