using Avalonia.Automation;
using Avalonia.Controls;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly List<EditorTab> _liveDocuments = [];
    private readonly HashSet<string> _deferredDrafts = new(StringComparer.Ordinal);
    private readonly WrapPanel _workStreamControls = new() { IsVisible = false };
    private readonly ComboBox _workStreamSelector = new() { MinWidth = 120 };
    private WorkspaceWorkStreams? _workStreams;
    private string? _workStreamRoot;
    private bool _projectingWorkStream;
    private bool _refreshingWorkStreamSelector;
    private bool _workStreamEditsPending;

    private Control BuildWorkStreamControls()
    {
        AutomationProperties.SetName(_workStreamSelector, "Active work-stream");
        _workStreamSelector.SelectionChanged += async (_, _) =>
        {
            if (_refreshingWorkStreamSelector || _workStreams is not { } arrangement) return;
            var index = _workStreamSelector.SelectedIndex;
            if (index < 0 || index >= arrangement.Streams.Length) return;

            var id = arrangement.Streams[index].Id;
            if (id == arrangement.ActiveId) return;
            RefreshWorkStreamSelector();
            await RunAsync(async () =>
            {
                var current = CaptureWorkStream();
                await ApplyWorkStreamAsync(current with { ActiveId = id });
            });
        };
        _workStreamControls.Children.Add(_workStreamSelector);
        _workStreamControls.Children.Add(ActionButton("Create…", CreateWorkStreamAsync));
        _workStreamControls.Children.Add(ActionButton("Manage…", ManageWorkStreamsAsync));
        return _workStreamControls;
    }

    private async Task LoadWorkStreamsAsync(string root)
    {
        if (_workStreamRoot is { } currentRoot && SamePath(currentRoot, root)) return;

        while (_protecting) await Task.Delay(20, _lifetime.Token);
        await SaveWorkStreamEditsAsync();
        var previousRoot = _workStreamRoot;
        var previousArrangement = _workStreams;
        _workStreamRoot = root;
        try
        {
            var loaded = await _state.LoadWorkStreamsAsync(root, _lifetime.Token);
            if (loaded is null)
            {
                var eligibleTabs = _items.Where(tab => tab.Session.Path is not null).OrderBy(RememberedPosition);
                var references = eligibleTabs.Select(StreamReference).OfType<string>().Distinct(WorkspacePathBoundary.Comparer).ToArray();
                var selected = Current is null ? null : StreamReference(Current);
                loaded = WorkspaceWorkStreams.Create(references, selected);
            }
            await ApplyWorkStreamAsync(loaded);
        }
        catch (Exception error) when (error is WorkspaceArrangementException)
        {
            _workStreamRoot = root;
            _workStreams = null;
            _status.Text = "Work-streams unavailable: " + error.Message;
            RefreshWorkStreamSelector();
        }
        catch
        {
            _workStreamRoot = previousRoot;
            _workStreams = previousArrangement;
            throw;
        }
    }

    private string? StreamReference(EditorTab tab)
    {
        if (_workStreamRoot is not { } root) return null;
        if (tab.Session.Path is not { } path) return tab.Session.IsDirty ? tab.Session.DraftKey : null;
        return WorkspacePathBoundary.Contains(root, path) ? Path.GetRelativePath(root, path) : null;
    }

    private EditorTab? FindStreamDocument(string reference)
    {
        if (reference.StartsWith("unsaved:", StringComparison.Ordinal))
        {
            return _liveDocuments.Find(tab => tab.Session.IsNew && tab.Session.DraftKey == reference);
        }

        if (_workStreamRoot is not { } root) return null;
        var path = WorkspaceMutationPolicy.Resolve(root, reference);
        return _liveDocuments.Find(tab => SamePath(tab.Session.Path, path));
    }

    private WorkspaceWorkStreams CaptureWorkStream()
    {
        var current = _workStreams ?? throw new InvalidOperationException("Open a workspace to use work-streams.");
        var visible = _items.Select(StreamReference).OfType<string>().Distinct(WorkspacePathBoundary.Comparer).ToArray();
        var remaining = current.Active.References.Where(reference => !visible.Contains(reference, WorkspacePathBoundary.Comparer)
                                                                    && !IsLiveStreamReference(reference));
        var selected = Current is { } tab ? StreamReference(tab) : null;
        return current.Replace(current.Active with
        {
            References = [..visible, ..remaining]
          , SelectedReference = selected ?? current.Active.SelectedReference
        });
    }

    private bool IsLiveStreamReference(string reference)
    {
        try { return FindStreamDocument(reference) is not null; }
        catch (ArgumentException) { return false; }
    }

    private void RemapWorkspacePaths(string previousPath, string newPath)
    {
        if (_workStreamRoot is not { } root || _workStreams is not { } arrangement) return;
        var references = arrangement.Streams.SelectMany(stream => stream.References).Distinct(WorkspacePathBoundary.Comparer).ToArray();
        foreach (var reference in references)
        {
            if (reference.StartsWith("unsaved:", StringComparison.Ordinal)) continue;
            string original;
            try { original = WorkspaceMutationPolicy.Resolve(root, reference); }
            catch (ArgumentException) { continue; }
            if (!WorkspacePathBoundary.Contains(previousPath, original, includeRoot: true)) continue;
            var suffix = Path.GetRelativePath(previousPath, original);
            var destination = Path.GetFullPath(Path.Combine(newPath, suffix));
            var replacement = WorkspacePathBoundary.Contains(root, destination) ? Path.GetRelativePath(root, destination) : null;
            RemapWorkStreamReference(reference, replacement);
        }
    }

    private void RemapWorkStreamReference(string? previous, string? replacement)
    {
        if (previous is null || _workStreams is not { } arrangement
            || WorkspacePathBoundary.Comparer.Equals(previous, replacement)) return;

        _workStreams = arrangement with
        {
            Streams = arrangement.Streams.Select(stream => stream with
            {
                References = stream.References.Select(reference => WorkspacePathBoundary.Comparer.Equals(reference, previous) ? replacement : reference)
                                              .OfType<string>()
                                              .Distinct(WorkspacePathBoundary.Comparer)
                                              .ToArray()
              , SelectedReference = WorkspacePathBoundary.Comparer.Equals(stream.SelectedReference, previous) ? replacement : stream.SelectedReference
            }).ToArray()
        };
        WorkStreamChanged();
    }

    private void WorkStreamChanged()
    {
        if (_projectingWorkStream || _workStreams is null) return;
        _workStreamEditsPending = true;
        RefreshWorkStreamSelector();
    }

    private async Task SaveWorkStreamEditsAsync()
    {
        if (!_workStreamEditsPending || _workStreamRoot is not { } root || _workStreams is null) return;
        var snapshot = CaptureWorkStream();
        _workStreamEditsPending = false;
        try
        {
            await _state.SaveWorkStreamsAsync(root, snapshot, _lifetime.Token);
            _workStreams = snapshot;
        }
        catch
        {
            _workStreamEditsPending = true;
            throw;
        }
    }

    private async Task ApplyWorkStreamAsync(WorkspaceWorkStreams arrangement)
    {
        var wasEnabled = _editorHost.IsEnabled;
        _editorHost.IsEnabled = false;
        try
        {
            await PrepareAndApplyWorkStreamAsync(arrangement);
        }
        finally
        {
            _editorHost.IsEnabled = wasEnabled;
        }
    }

    private async Task PrepareAndApplyWorkStreamAsync(WorkspaceWorkStreams arrangement)
    {
        if (_workStreamRoot is not { } root) return;
        while (_protecting) await Task.Delay(20, _lifetime.Token);
        var previouslySelected = Current;
        var destination = new List<(EditorTab? LiveTab, DocumentSession? LoadedSession)>();
        var unavailable = new List<string>();
        foreach (var reference in arrangement.Active.References.Distinct(WorkspacePathBoundary.Comparer))
        {
            try
            {
                if (FindStreamDocument(reference) is { } existing)
                {
                    destination.Add((existing, null));
                    continue;
                }
                if (reference.StartsWith("unsaved:", StringComparison.Ordinal))
                {
                    if (_deferredDrafts.Contains(reference)) unavailable.Add(reference);
                    continue;
                }

                var path = WorkspaceMutationPolicy.Resolve(root, reference);
                EnsureWorkStreamPathCanRestore(root, path);
                if (_deferredDrafts.Contains(DocumentSession.FileDraftKey(path)))
                {
                    unavailable.Add(reference);
                    continue;
                }
                destination.Add((null, await _documents.OpenAsync(path, _lifetime.Token)));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                unavailable.Add(reference);
            }
        }

        foreach (var tab in _liveDocuments.Where(tab => tab.Session.IsDirty))
        {
            await _documents.ProtectAsync(tab.Session, _lifetime.Token);
        }

        await _state.SaveWorkStreamsAsync(root, arrangement, _lifetime.Token);
        var external = _items.Where(tab => tab.Session.Path is { } path && !WorkspacePathBoundary.Contains(root, path)).ToArray();
        var formerlyVisible = _items.ToArray();
        _projectingWorkStream = true;
        try
        {
            _workStreams = arrangement;
            _items.Clear();
            foreach (var entry in destination)
            {
                if (entry.LiveTab is { } existing) _items.Add(existing);
                else if (entry.LoadedSession is { } session) AddTab(session);
            }
            foreach (var tab in external) _items.Add(tab);
            foreach (var tab in formerlyVisible.Where(tab => tab.Session.IsNew && !tab.Session.IsDirty && !_items.Contains(tab)))
            {
                ReleaseLiveDocument(tab);
            }

            var selected = arrangement.Active.SelectedReference;
            _tabs.SelectedItem = _items.FirstOrDefault(tab => selected is not null
                                                              && WorkspacePathBoundary.Comparer.Equals(selected, StreamReference(tab)))
                                 ?? (previouslySelected is not null && external.Contains(previouslySelected) ? previouslySelected : null)
                                 ?? _items.FirstOrDefault();
            _workStreamEditsPending = false;
        }
        finally
        {
            _projectingWorkStream = false;
        }

        ActivateCurrent();
        WatchDocuments();
        RefreshWorkStreamSelector();
        if (unavailable.Count > 0) _status.Text = "Work-stream tabs unavailable: " + string.Join(", ", unavailable);
    }

    private static void EnsureWorkStreamPathCanRestore(string root, string path)
    {
        for (var current = path; WorkspacePathBoundary.Contains(root, current, includeRoot: true);)
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException("Automatic work-stream restore skips linked paths.");
            }
            if (SamePath(current, root) || Path.GetDirectoryName(current) is not { } parent) break;
            current = parent;
        }
    }

    private void ReleaseLiveDocument(EditorTab tab)
    {
        _liveDocuments.Remove(tab);
        _previewScrollSynchronization.Detach(tab.Editor);
        tab.SpellingCancellation?.Cancel();
        tab.SpellingCancellation?.Dispose();
    }

    private void RefreshWorkStreamSelector()
    {
        if (_refreshingWorkStreamSelector) return;
        _refreshingWorkStreamSelector = true;
        try
        {
            _workStreamControls.IsVisible = _workStreams is not null;
            if (_workStreams is not { } arrangement) return;

            var active = arrangement.ActiveId;
            var choices = arrangement.Streams.Select(stream =>
            {
                var references = stream.Id == active
                    ? stream.References.Concat(_items.Select(StreamReference).OfType<string>())
                    : stream.References;
                var hasDraft = references.Any(reference => IsLiveStreamReference(reference)
                                                            && FindStreamDocument(reference)?.Session.IsDirty == true);
                return hasDraft ? stream.Name + " (Unsaved edits)" : stream.Name;
            }).ToArray();
            if (_workStreamSelector.ItemsSource is not IEnumerable<string> shown || !shown.SequenceEqual(choices))
            {
                _workStreamSelector.ItemsSource = choices;
            }
            _workStreamSelector.SelectedIndex = Array.FindIndex(arrangement.Streams, stream => stream.Id == active);
        }
        finally
        {
            _refreshingWorkStreamSelector = false;
        }
    }
}
