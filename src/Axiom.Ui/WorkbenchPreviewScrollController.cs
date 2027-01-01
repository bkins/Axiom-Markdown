using Avalonia.Input;
using Avalonia.Threading;
using AvaloniaEdit;

namespace Axiom.Ui;

public sealed class WorkbenchPreviewScrollController : IDisposable
{
    private readonly Func<WorkbenchPreviewScrollContext?> _getContext;
    private readonly Func<string, Task<string?>> _invokeScript;
    private readonly Action<Exception> _reportError;
    private readonly Func<long> _timestamp;
    private readonly HashSet<TextEditor> _editors = [];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private bool _running;
    private bool _disposed;
    private int _lastUserCounter;
    private long _suppressEditorUntil;
    private long _generation;

    public bool Enabled { get; private set; }
    public bool EditorScrollPending { get; set; }

    public WorkbenchPreviewScrollController(Func<WorkbenchPreviewScrollContext?> getContext
                                          , Func<string, Task<string?>>          invokeScript
                                          , Action<Exception>                    reportError
                                          , Func<long>?                          timestamp = null)
    {
        ArgumentNullException.ThrowIfNull(getContext);
        ArgumentNullException.ThrowIfNull(invokeScript);
        ArgumentNullException.ThrowIfNull(reportError);
        _getContext   = getContext;
        _invokeScript = invokeScript;
        _reportError  = reportError;
        _timestamp    = timestamp ?? (() => Environment.TickCount64);
        _timer.Tick += async (_, _) => await SynchronizeAsync();
    }

    public void Start() => _timer.Start();

    public void SetEnabled(bool enabled)
    {
        _generation++;
        Enabled = enabled;
        EditorScrollPending = enabled;
    }

    public void Attach(TextEditor editor)
    {
        if (!_editors.Add(editor)) return;
        editor.PointerWheelChanged += EditorWheelChanged;
        editor.TextArea.TextView.ScrollOffsetChanged += EditorOffsetChanged;
    }

    public void Detach(TextEditor editor)
    {
        if (!_editors.Remove(editor)) return;
        editor.PointerWheelChanged -= EditorWheelChanged;
        editor.TextArea.TextView.ScrollOffsetChanged -= EditorOffsetChanged;
    }

    public void Reset(bool resetUserCounter = true)
    {
        _generation++;
        EditorScrollPending = false;
        if (resetUserCounter) _lastUserCounter = 0;
        _suppressEditorUntil = _timestamp() + 500;
    }

    public async Task SynchronizeAsync()
    {
        if (!Enabled || _running || _disposed || _getContext() is not { } context) return;
        _running = true;
        var generation = _generation;
        try
        {
            var editor = context.Editor;
            if (EditorScrollPending)
            {
                editor.UpdateLayout();
                editor.TextArea.TextView.EnsureVisualLines();
                var line = editor.TextArea.TextView.GetDocumentLineByVisualTop(editor.TextArea.TextView.VerticalOffset).LineNumber;
                EditorScrollPending = false;
                if (!IsCurrent(context, generation)) return;
                await _invokeScript(WorkbenchPreviewLocation.ScrollToSource(context.Token, editor.Document.GetLineByNumber(line).Offset));
                return;
            }
            var result = await _invokeScript(WorkbenchPreviewScrollScript.ReadUserScroll(context.Token));
            if (!IsCurrent(context, generation) || WorkbenchPreviewScrollSnapshot.Parse(result) is not { } snapshot) return;
            if (snapshot.UserCounter == _lastUserCounter) return;
            _lastUserCounter = snapshot.UserCounter;
            var offset = Math.Clamp(snapshot.SourceOffset, 0, editor.Document.TextLength);
            _suppressEditorUntil = _timestamp() + 350;
            editor.ScrollToLine(editor.Document.GetLineByOffset(offset).LineNumber);
        }
        catch (Exception error)
        {
            if (!_disposed) _reportError(error);
        }
        finally
        {
            _running = false;
        }
    }

    private bool IsCurrent(WorkbenchPreviewScrollContext captured, long generation)
    {
        return !_disposed && Enabled && generation == _generation && _getContext() is { } current && ReferenceEquals(current.DocumentIdentity, captured.DocumentIdentity)
            && ReferenceEquals(current.Editor, captured.Editor) && current.Token == captured.Token && current.Source == captured.Source;
    }

    private void EditorWheelChanged(object? sender, PointerWheelEventArgs eventArgs) => _suppressEditorUntil = 0;

    private void EditorOffsetChanged(object? sender, EventArgs eventArgs)
    {
        if (Enabled && !_disposed && _timestamp() > _suppressEditorUntil && _getContext() is { } context
            && ReferenceEquals(sender, context.Editor.TextArea.TextView)) EditorScrollPending = true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Enabled = false;
        EditorScrollPending = false;
        _timer.Stop();
        foreach (var editor in _editors.ToArray()) Detach(editor);
    }
}
