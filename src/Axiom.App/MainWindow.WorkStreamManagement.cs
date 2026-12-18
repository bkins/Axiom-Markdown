using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task CreateWorkStreamAsync()
    {
        var name = await TextEntryDialog.ShowAsync(this, "Create work-stream", "Enter a work-stream name.", "");
        if (name is null) return;

        var start = await ChoiceDialog.ShowAsync(this, "Starting tabs", "Choose the tabs for the new work-stream."
                                               , "Start empty", "Use current open tabs", "Cancel");
        if (start == "Cancel") return;
        var snapshot = CaptureWorkStream();
        EnsureWorkStreamNameAvailable(snapshot, name);
        var created = start == "Use current open tabs"
            ? snapshot.Active with { Id = Guid.NewGuid(), Name = name }
            : new WorkStream(Guid.NewGuid(), name, [], null);

        await ApplyWorkStreamAsync(snapshot with { Streams = [..snapshot.Streams, created], ActiveId = created.Id });
    }

    private async Task ManageWorkStreamsAsync()
    {
        var snapshot = CaptureWorkStream();
        var selected = await ChoiceDialog.ShowAsync(this, "Manage work-streams", "Choose a work-stream to manage."
                                                  , [..snapshot.Streams.Select(stream => stream.Name), "Cancel"]);
        if (selected == "Cancel") return;

        var stream = snapshot.Streams.Single(item => item.Name == selected);
        var options = stream.Id == snapshot.GeneralId
            ? new[] { "Move earlier", "Move later", "Cancel" }
            : new[] { "Rename", "Move earlier", "Move later", "Delete", "Cancel" };
        var action = await ChoiceDialog.ShowAsync(this, stream.Name, "Choose a work-stream action.", options);
        switch (action)
        {
            case "Rename":
                var name = await TextEntryDialog.ShowAsync(this, "Rename work-stream", "Enter a work-stream name.", stream.Name);
                if (name is null || name == stream.Name) return;
                EnsureWorkStreamNameAvailable(snapshot, name, stream.Id);
                snapshot = snapshot.Replace(stream with { Name = name });
                break;
            case "Move earlier":
            case "Move later":
                var streams = snapshot.Streams.ToList();
                var source = streams.IndexOf(stream);
                var target = source + (action == "Move earlier" ? -1 : 1);
                if (target < 0 || target >= streams.Count) return;
                streams.RemoveAt(source);
                streams.Insert(target, stream);
                snapshot = snapshot with { Streams = streams.ToArray() };
                break;
            case "Delete":
                var decision = await ChoiceDialog.ShowAsync(this, "Delete work-stream", $"Delete {stream.Name}? Its Markdown files are kept."
                                                           , "Delete arrangement", "Cancel");
                if (decision != "Delete arrangement") return;
                snapshot = RemoveWorkStream(snapshot, stream);
                break;
            default:
                return;
        }
        await ApplyWorkStreamAsync(snapshot);
    }

    private WorkspaceWorkStreams RemoveWorkStream(WorkspaceWorkStreams snapshot, WorkStream removed)
    {
        var remaining = snapshot.Streams.Where(stream => stream.Id != removed.Id).ToArray();
        var transfer = removed.References.Where(reference => IsLiveStreamReference(reference)
                                                              && FindStreamDocument(reference)?.Session.IsDirty == true
                                                              && !remaining.Any(stream => stream.References.Contains(reference, WorkspacePathBoundary.Comparer)));
        var general = remaining.Single(stream => stream.Id == snapshot.GeneralId);
        var updated = snapshot with
        {
            Streams = remaining
          , ActiveId = snapshot.ActiveId == removed.Id ? snapshot.GeneralId : snapshot.ActiveId
        };
        return updated.Replace(general with { References = [..general.References, ..transfer] });
    }

    private static void EnsureWorkStreamNameAvailable(WorkspaceWorkStreams snapshot, string name, Guid? except = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 80 || name.Equals("Cancel", StringComparison.OrdinalIgnoreCase)
            || snapshot.Streams.Any(stream => stream.Id != except && stream.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Choose a unique work-stream name up to 80 characters, excluding Cancel.");
        }
    }
}
