using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private void Format(MarkdownEditKind kind)
    {
        if (Current is not { } tab)
        {
            return;
        }

        var editor = tab.Editor;
        var result = new MarkdownEditService().Apply(editor.Text
                                                   , editor.SelectionStart
                                                   , editor.SelectionLength
                                                   , kind);
        if (!result.Changed)
        {
            return;
        }

        editor.Document.Replace(0, editor.Document.TextLength, result.Text);
        editor.Select(result.SelectionStart, result.SelectionLength);
        editor.Focus();
    }

    private async Task FindAsync()
    {
        if (Current is not { } tab) return;
        var document = tab.Editor.Document;
        var draftKey = tab.Session.DraftKey;
        var window = new WorkbenchFindReplaceWindow(tab.Editor, () => !_closing && _items.Contains(tab)
            && ReferenceEquals(Current, tab) && tab.Session.DraftKey == draftKey && ReferenceEquals(tab.Editor.Document, document));
        await window.ShowDialog(this);
        if (ReferenceEquals(Current, tab)) tab.Editor.TextArea.Focus();
    }

    private void OnMenuKeyUp(object?      sender
                           , KeyEventArgs eventArgs)
    {
        if (_menuKeyboard?.HandleKeyUp(eventArgs) is not { FocusMenu: true })
        {
            return;
        }

        FocusMainMenu();
        eventArgs.Handled = true;
    }

    private async void OnKeyDown(object?      sender
                               , KeyEventArgs eventArgs)
    {
        var menuAction = _menuKeyboard?.HandleKeyDown(eventArgs);
        if (menuAction is not null)
        {
            eventArgs.Handled = true;
            if (menuAction.FocusMenu)
            {
                FocusMainMenu();
            }
            else
            {
                OpenMainMenu(menuAction.Section);
            }

            return;
        }

        if (HandleFocusedViewKey(eventArgs))
        {
            eventArgs.Handled = true;
            return;
        }
        if (eventArgs.Key == Key.F1 && eventArgs.KeyModifiers == KeyModifiers.None)
        {
            eventArgs.Handled = true;
            await ShowHelpAsync(HelpContext());
            return;
        }
        if (eventArgs.Key == Key.Tab && eventArgs.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
        {
            eventArgs.Handled = true;
            if (!_busy && !_closing) await QueueTabCycleAsync(eventArgs.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1);
            return;
        }
        if (eventArgs.Key == Key.Apps || eventArgs.Key == Key.F10 && eventArgs.KeyModifiers == KeyModifiers.Shift)
        {
            if (_tabs.IsKeyboardFocusWithin)
            {
                var focused = eventArgs.Source as Control;
                var header = focused as WorkbenchTabHeader ?? focused?.GetVisualAncestors().OfType<WorkbenchTabHeader>().FirstOrDefault();
                header ??= (focused?.DataContext as EditorTab)?.Header ?? Current?.Header;
                if (header is not null)
                {
                    _keyboardContextTarget = header;
                    eventArgs.Handled = true;
                    return;
                }
            }
            if (_folderFiles.IsKeyboardFocusWithin)
            {
                _keyboardContextTarget = _folderFiles;
                eventArgs.Handled      = true;
                return;
            }

            if (Current?.Editor is { IsKeyboardFocusWithin: true } editor)
            {
                _keyboardContextTarget = editor;
                eventArgs.Handled      = true;
                return;
            }
        }

        if (eventArgs.Key == Key.H && eventArgs.KeyModifiers == KeyModifiers.Control && Current?.Editor?.IsKeyboardFocusWithin == true)
        {
            eventArgs.Handled = true;
            await _sharedCommands.ExecuteAsync("editor.find");
            return;
        }
        if (eventArgs is { Key: Key.V, KeyModifiers: KeyModifiers.Control } 
         && Current?.Editor?.IsKeyboardFocusWithin == true
         && _sharedCommands.Find("editor.pasteImage") is { } imagePaste 
         && imagePaste.Availability().Enabled)
        {
            var pasteEditor = Current.Editor;
            eventArgs.Handled = true;
            ImageAssetSnapshot? clipboardImage = null;
            try
            {
                clipboardImage = await ReadClipboardImageFileAsync();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _status.Text = "Clipboard image file could not be pasted: " + error.Message;
                return;
            }
            catch (Exception error) when (error is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.ExternalException)
            {
                // Continue with bitmap or ordinary text paste when the clipboard has no usable file list.
            }
            if (clipboardImage is null)
            {
                try
                {
                    using var bitmap = await ReadClipboardBitmapAsync();
                    if (bitmap is not null) clipboardImage = SnapshotBitmap(bitmap);
                }
                catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.ExternalException)
                {
                    // Continue with the editor's regular text paste when no supported image is available.
                }
            }

            if (_closing || !ReferenceEquals(Current?.Editor, pasteEditor) || !pasteEditor.IsKeyboardFocusWithin) return;
            if (clipboardImage is not null)
            {
                _shortcutClipboardImage = clipboardImage;
                try
                {
                    await _sharedCommands.ExecuteAsync("editor.pasteImage");
                }
                finally
                {
                    _shortcutClipboardImage = null;
                }
                return;
            }
            pasteEditor.Paste();
            return;
        }

        var commandId = WorkbenchShortcutRouter.Find(_shortcutBindings, eventArgs);
        if (commandId is null 
         || NativeShortcutIds.Contains(commandId) 
         || commandId.StartsWith("editor.format.", StringComparison.Ordinal) 
         && Current?.Editor?.IsKeyboardFocusWithin != true)
        {
            return;
        }
        eventArgs.Handled = true;
        await _sharedCommands.ExecuteAsync(commandId);
    }
}
