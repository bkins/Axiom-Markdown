using Avalonia.Threading;
using AvaloniaEdit.Editing;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private WorkbenchCommandAvailability SymbolAvailability()
    {
        var tab = Current;
        var allowed = tab is not null && !tab.Editor.IsReadOnly && tab.Editor.TextArea.Selection is not RectangleSelection
            && !SymbolSelectionTouchesIdentity(tab.Session.Text, tab.Editor.SelectionStart);
        return new(allowed, allowed ? null : "Choose writable body text outside the document identity line and rectangular selection.");
    }

    private async Task InsertSymbolAsync()
    {
        if (Current is not { } tab || tab.Editor.IsReadOnly || tab.Editor.TextArea.Selection is RectangleSelection) return;
        var source = tab.Session.Text;
        var start = tab.Editor.SelectionStart;
        var length = tab.Editor.SelectionLength;
        if (SymbolSelectionTouchesIdentity(source, start))
        {
            _status.Text = "Choose a position outside the document identity line.";
            return;
        }
        var symbol = await new WorkbenchUnicodeWindow().ShowDialog<string?>(this);
        if (symbol is null) return;
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        if (!ReferenceEquals(Current, tab) || !_items.Contains(tab) || tab.Session.Text != source || tab.Editor.IsReadOnly
            || SymbolSelectionTouchesIdentity(source, start))
        {
            _status.Text = "Document changed while the picker was open. Reopen the picker for the current source.";
            return;
        }
        using (tab.Editor.Document.RunUpdate()) tab.Editor.Document.Replace(start, length, symbol);
        tab.Editor.Select(start + symbol.Length, 0);
        tab.Editor.TextArea.Focus();
        _status.Text = "Inserted Unicode symbol. Undo restores the previous source.";
    }

    private static bool SymbolSelectionTouchesIdentity(string source, int start)
    {
        if (DocumentIdCodec.Find(source) is null) return false;
        var end = source.IndexOf('\n');
        return end < 0 || start <= end;
    }
}
