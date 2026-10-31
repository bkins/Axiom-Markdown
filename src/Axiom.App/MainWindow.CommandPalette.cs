using Avalonia.Input;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task ShowCommandPaletteAsync()
    {
        var tab = Current;
        var text = tab?.Session.Text;
        var selectionStart = tab?.Editor.SelectionStart ?? 0;
        var selectionLength = tab?.Editor.SelectionLength ?? 0;
        var focus = FocusManager?.GetFocusedElement() as InputElement;
        var entries = _sharedCommands.Commands.Select(command => new WorkbenchPaletteCommand(command.Id
                                                                                           , command.Title
                                                                                           , StandardShortcuts.GetValueOrDefault(command.Id)))
                                             .ToArray();
        var palette = new WorkbenchCommandPaletteWindow(_sharedCommands, entries)
                      {
                          RequestedThemeVariant = RequestedThemeVariant
                      };
        var selected = await palette.ShowDialog<string?>(this);
        focus?.Focus();
        while (_busy && !_closing)
        {
            await _activeOperation;
        }
        if (selected is not null)
        {
            if (selected.StartsWith("editor.", StringComparison.Ordinal))
            {
                if (!ReferenceEquals(Current, tab) || tab?.Session.Text != text)
                {
                    _status.Text = "Document changed while the palette was open. Reopen the palette for the current source.";
                    return;
                }
                tab?.Editor.Select(selectionStart, selectionLength);
            }
            await _sharedCommands.ExecuteAsync(selected);
        }
    }
}
