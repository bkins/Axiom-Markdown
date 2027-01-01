using Avalonia.Input;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchTabHistory<EditorTab> _tabHistory = new();
    private Task _tabCycleOperation = Task.CompletedTask;
    private bool _cyclingTabSelection;

    private Task QueueTabCycleAsync(int? direction)
    {
        var previous = _tabCycleOperation;
        return _tabCycleOperation = RunAsync();
        async Task RunAsync()
        {
            await previous;
            if (direction is null)
            {
                _tabHistory.End(Current, _items);
                return;
            }
            if (Current is not { } current) return;
            var target = _tabHistory.Step(current, _items, direction.Value);
            if (target is null) return;
            _cyclingTabSelection = true;
            try
            {
                _tabs.SelectedItem = target;
            }
            finally
            {
                _cyclingTabSelection = false;
            }
        }
    }

    private Task CycleDocumentTabAsync(int direction)
    {
        if (_items.Count < 2) return Task.CompletedTask;
        var index = (_tabs.SelectedIndex + direction + _items.Count) % _items.Count;
        _tabHistory.Cancel();
        _tabs.SelectedItem = _items[index];
        return Task.CompletedTask;
    }

    private async void OnTabCycleKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key is Key.LeftCtrl or Key.RightCtrl) await QueueTabCycleAsync(null);
    }
}
