using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Axiom.Ui;

public sealed class WorkbenchTabDragController<TTab> where TTab : class
{
    public static DataFormat<string> Format { get; } = DataFormat.CreateStringApplicationFormat("Axiom.TabOrder");

    private readonly WorkbenchTabStrip                   _strip;
    private readonly WorkbenchTabDragOptions<TTab>        _options;
    private readonly WorkbenchTabDragState<TTab>          _state = new();
    private PointerPressedEventArgs?                     _press;
    private TTab?                                       _source;
    private Point                                       _origin;
    private ListBoxItem?                                _target;

    public WorkbenchTabDragSession<TTab>? ActiveSession => _state.Active;

    public WorkbenchTabDragSession<TTab>? FindSession(string? token)
    {
        return _state.FindSession(token, _options.CanChange(), _options.IsOpen);
    }

    public WorkbenchTabDragController(WorkbenchTabStrip strip, WorkbenchTabDragOptions<TTab> options)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.CanChange);
        ArgumentNullException.ThrowIfNull(options.IsOpen);
        ArgumentNullException.ThrowIfNull(options.CaptureContext);
        ArgumentNullException.ThrowIfNull(options.Reorder);
        ArgumentNullException.ThrowIfNull(options.ReportFailure);
        _strip   = strip;
        _options = options;
        strip.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        strip.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        DragDrop.SetAllowDrop(strip, true);
        strip.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        strip.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ClearTarget());
        strip.AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs eventArgs)
    {
        _press  = null;
        _source = null;
        if (!_options.CanChange() || !eventArgs.GetCurrentPoint(_strip).Properties.IsLeftButtonPressed) return;
        if (eventArgs.Source is Control control && (control is Button || control.GetVisualAncestors().OfType<Button>().Any())) return;
        if (Container(eventArgs.Source)?.DataContext is not TTab tab || !_options.IsOpen(tab)) return;
        _press  = eventArgs;
        _source = tab;
        _origin = eventArgs.GetPosition(_strip);
    }

    private async void OnMoved(object? sender, PointerEventArgs eventArgs)
    {
        if (_state.Active is not null || _press is not { } press || _source is not { } source
            || !eventArgs.GetCurrentPoint(_strip).Properties.IsLeftButtonPressed || !_options.CanChange() || !_options.IsOpen(source)) return;
        var distance = eventArgs.GetPosition(_strip) - _origin;
        if (Math.Abs(distance.X) < 6 && Math.Abs(distance.Y) < 6) return;
        var session = _state.Begin(source, _options.CaptureContext(source));
        _options.SessionChanged?.Invoke(session);
        var transfer = new DataTransfer();
        var item = new DataTransferItem();
        item.Set(Format, session.Token);
        transfer.Add(item);
        try
        {
            await DragDrop.DoDragDropAsync(press, transfer, DragDropEffects.Move);
        }
        catch (Exception error)
        {
            _options.ReportFailure(error);
        }
        finally
        {
            _state.End();
            _press  = null;
            _source = null;
            ClearTarget();
            _options.SessionChanged?.Invoke(null);
        }
    }

    private void OnDragOver(object? sender, DragEventArgs eventArgs)
    {
        if (!eventArgs.DataTransfer.Contains(Format)) return;
        eventArgs.Handled = true;
        ClearTarget();
        var container = Container(eventArgs.Source);
        var valid = container?.DataContext is TTab target && _state.CanDrop(eventArgs.DataTransfer.TryGetValue(Format), target, _options.CanChange(), _options.IsOpen);
        eventArgs.DragEffects = valid ? DragDropEffects.Move : DragDropEffects.None;
        if (valid)
        {
            _target = container;
            _target!.Classes.Add("tab-drop");
        }
    }

    private async void OnDrop(object? sender, DragEventArgs eventArgs)
    {
        if (!eventArgs.DataTransfer.Contains(Format)) return;
        eventArgs.Handled = true;
        var target = Container(eventArgs.Source)?.DataContext as TTab;
        ClearTarget();
        if (target is null || !_state.CanDrop(eventArgs.DataTransfer.TryGetValue(Format), target, _options.CanChange(), _options.IsOpen)) return;
        try
        {
            await _options.Reorder(_state.Active!.Source, target);
        }
        catch (Exception error)
        {
            _options.ReportFailure(error);
        }
    }

    private ListBoxItem? Container(object? source)
    {
        var container = source is Control control ? control as ListBoxItem ?? control.GetVisualAncestors().OfType<ListBoxItem>().FirstOrDefault() : null;
        return container?.GetVisualAncestors().Contains(_strip) == true ? container : null;
    }

    private void ClearTarget()
    {
        _target?.Classes.Remove("tab-drop");
        _target = null;
    }
}
