namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task VerifyWorkspaceActivationAsync()
    {
        try
        {
            await WorkspaceActivationProbe.WaitForAsync(() => _folder is not null, "Initial workspace did not open.");
            var source = Path.Combine(_folder!, "sample.md");
            const string saved = "# Saved source";
            const string dirty = "# Unsaved source";
            await File.WriteAllTextAsync(source, saved);
            await OpenAsync(source);
            var tab = Current ?? throw new IOException("The sample did not open.");
            tab.Editor.Text = dirty;
            var destination = Path.Combine(WorkspaceActivationProbe.Root!, "Folder café");
            Directory.CreateDirectory(destination);

            await WorkspaceActivationProbe.ForwardAsync(destination);
            await WorkspaceActivationProbe.WaitForAsync(() => _folder == destination && !_openingExternal, "Forwarded workspace did not open.");
            WorkspaceActivationProbe.Require(Current == tab && tab.Editor.Text == dirty, "The workspace switch did not retain the dirty tab.");
            WorkspaceActivationProbe.Require(await File.ReadAllTextAsync(source) == saved, "Forwarding changed the saved source.");
            await WorkspaceActivationProbe.WriteResultAsync(new { InitialWorkspaceOpened = true, DirtyTabRetained = true, RunningSwitchOpened = true, SavedTextPreserved = true });
        }
        catch (Exception failure)
        {
            await WorkspaceActivationProbe.WriteFailureAsync(failure);
        }
        finally
        {
            CloseForReview();
        }
    }
}
