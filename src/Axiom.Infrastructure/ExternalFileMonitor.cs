namespace Axiom.Infrastructure;

public sealed class ExternalFileMonitor : IDisposable
{
    private readonly object _eventSync = new();
    private FileSystemWatcher? _watcher;
    private Timer? _timer;
    private string? _path;
    private bool _pendingChanged;
    private readonly List<(string OldPath, string NewPath)> _pendingRenames = [];
    private readonly Dictionary<string, ExternalFileMonitor> _children = new(Axiom.Core.WorkspacePathBoundary.Comparer);
    private bool _disposed;
    public event EventHandler<string>? Changed;
    public event EventHandler<(string OldPath, string NewPath)>? Renamed;
    public void Watch(string? path)
    {
        DisposeChildren();
        DisposeWatcher();
        _path = path is null ? null : Path.GetFullPath(path);
        if (_path is null || Path.GetDirectoryName(_path) is not { } directory || !Directory.Exists(directory))
        {
            return;
        }

        _watcher = new FileSystemWatcher(directory)
                   {
                       Filter              = Path.GetFileName(_path)
                     , NotifyFilter        = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
                     , EnableRaisingEvents = true
                   };
        _watcher.Changed += (_, _) => ScheduleChanged();
        _watcher.Deleted += (_, _) => ScheduleChanged();
        _watcher.Renamed += (_, eventArgs) => ScheduleRenamed(eventArgs.OldFullPath, eventArgs.FullPath);
    }

    public void WatchMany(IEnumerable<string> paths)
    {
        DisposeWatcher();
        _path = null;
        var normalized = paths.Select(Path.GetFullPath).ToHashSet(Axiom.Core.WorkspacePathBoundary.Comparer);
        foreach (var removed in _children.Keys.Where(path => !normalized.Contains(path)).ToArray())
        {
            _children[removed].Dispose();
            _children.Remove(removed);
        }

        foreach (var path in normalized)
        {
            if (_children.ContainsKey(path))
            {
                continue;
            }

            var child = new ExternalFileMonitor();
            child.Changed += (_, changed) => Changed?.Invoke(this, changed);
            child.Renamed += (_, renamed) => Renamed?.Invoke(this, renamed);
            child.Watch(path);
            _children.Add(path, child);
        }
    }

    private void DisposeChildren()
    {
        foreach (var child in _children.Values)
        {
            child.Dispose();
        }

        _children.Clear();
    }

    private void ScheduleChanged()
    {
        lock (_eventSync)
        {
            if (_disposed) return;
            _pendingChanged = true;
            ScheduleDispatchLocked();
        }
    }

    private void ScheduleRenamed(string oldPath, string newPath)
    {
        lock (_eventSync)
        {
            if (_disposed) return;
            _pendingRenames.Add((oldPath, newPath));
            ScheduleDispatchLocked();
        }
    }

    private void ScheduleDispatchLocked()
    {
        _timer ??= new Timer(_ => DispatchPendingEvents(), null, Timeout.Infinite, Timeout.Infinite);
        _timer.Change(250, Timeout.Infinite);
    }

    private void DispatchPendingEvents()
    {
        string? path;
        bool changed;
        (string OldPath, string NewPath)[] renames;
        lock (_eventSync)
        {
            if (_disposed) return;
            path = _path;
            changed = _pendingChanged;
            renames = _pendingRenames.ToArray();
            _pendingChanged = false;
            _pendingRenames.Clear();
            _timer?.Change(Timeout.Infinite, Timeout.Infinite);
        }

        if (path is null) return;
        var relevantRename = false;
        foreach (var rename in renames)
        {
            if (Axiom.Core.WorkspacePathBoundary.Comparer.Equals(path, Path.GetFullPath(rename.OldPath)))
            {
                relevantRename = true;
                if (File.Exists(path))
                {
                    Changed?.Invoke(this, path);
                }
                else if (File.Exists(rename.NewPath))
                {
                    Renamed?.Invoke(this, rename);
                }
                else
                {
                    Changed?.Invoke(this, path);
                }
            }
            else if (Axiom.Core.WorkspacePathBoundary.Comparer.Equals(path, Path.GetFullPath(rename.NewPath)) && File.Exists(path))
            {
                relevantRename = true;
                Changed?.Invoke(this, path);
            }
        }

        if (changed && !relevantRename) Changed?.Invoke(this, path);
    }

    private void DisposeWatcher()
    {
        lock (_eventSync)
        {
            _timer?.Dispose();
            _timer = null;
            _pendingChanged = false;
            _pendingRenames.Clear();
        }
        _watcher?.Dispose();
        _watcher = null;
    }

    public void Dispose()
    {
        DisposeChildren();
        lock (_eventSync) _disposed = true;
        DisposeWatcher();
        GC.SuppressFinalize(this);
    }
}
