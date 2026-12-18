using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private IReadOnlyList<TabOrderEntry> _rememberedTabOrder = [];
    private WorkbenchTabDragController<EditorTab>? _tabDragController;

    private void InitializeTabOrder()
    {
        try
        {
            _rememberedTabOrder = new TabOrderStore(_paths.Root).Load().Entries;
        }
        catch (Exception error)
        {
            _status.Text = "Saved tab order unavailable; the file was retained: " + error.Message;
        }
    }

    private void InitializeTabDrag()
    {
        var options = new WorkbenchTabDragOptions<EditorTab>(() => !_busy && !_closing
                                                          , _items.Contains
                                                          , tab => new TabFolderDragContext(_folder, tab.Session.Path)
                                                          , (source, target) => RunAsync(() =>
                                                            {
                                                                MoveTab(source, _items.IndexOf(target));
                                                                return Task.CompletedTask;
                                                            })
                                                          , error => _status.Text = "Tab drag did not complete: " + error.Message
                                                          , _ => ClearExplorerDropTarget());
        _tabDragController = new WorkbenchTabDragController<EditorTab>(_tabs, options);
    }

    private void RememberTabOrder()
    {
        if (_workStreams is not null)
        {
            WorkStreamChanged();
            return;
        }
        var entries = _items.Select(tab => new TabOrderEntry(tab.Session.DraftKey, tab.Session.Path)).ToList();
        new TabOrderStore(_paths.Root).Save(new TabOrderSnapshot { Entries = entries });
        _rememberedTabOrder = entries;
    }

    private int RememberedPosition(EditorTab tab)
    {
        for (var index = 0; index < _rememberedTabOrder.Count; index++)
        {
            if (_rememberedTabOrder[index].DraftKey == tab.Session.DraftKey) return index;
        }
        if (tab.Session.Path is not { } path) return int.MaxValue;
        for (var index = 0; index < _rememberedTabOrder.Count; index++)
        {
            if (WorkspacePathBoundary.Comparer.Equals(_rememberedTabOrder[index].Path, path)) return index;
        }
        return int.MaxValue;
    }

    private void ApplyRememberedTabOrder()
    {
        if (_projectingWorkStream || _workStreams is not null) return;
        if (_rememberedTabOrder.Count == 0 || _items.Count < 2) return;
        var ordered = _items.OrderBy(RememberedPosition).ToArray();
        var active = Current;
        _selectingTab = true;
        try
        {
            for (var index = 0; index < ordered.Length; index++)
            {
                var current = _items.IndexOf(ordered[index]);
                if (current != index) _items.Move(current, index);
            }
            _tabs.SelectedItem = active;
        }
        finally
        {
            _selectingTab = false;
        }
    }
}
