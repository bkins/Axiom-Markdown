using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task OpenPickerAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                                                              {
                                                                  AllowMultiple  = true
                                                                , Title          = "Open Markdown"
                                                                , FileTypeFilter = [MarkdownType]
                                                              });
        foreach (var file in files)
        {
            if (file.TryGetLocalPath() is { } path)
            {
                await OpenAsync(path);
            }
        }
    }

    internal async Task OpenAsync(string path)
    {
        path = Path.GetFullPath(path);
        ValidateMarkdownPath(path);
        if (Documents.FirstOrDefault(tab => SamePath(tab.Session.Path, path)) is { } existing)
        {
            if (!_items.Contains(existing)) _items.Add(existing);
            _tabs.SelectedItem = existing;
            WorkStreamChanged();
            RevealActiveFolderDocument();
            RememberRecentDocument(path);
            return;
        }

        if (_deferredDrafts.Contains(DocumentSession.FileDraftKey(path)))
        {
            await OpenDeferredDraftAsync(path);
            return;
        }
        AddTab(await _documents.OpenAsync(path));
        RememberRecentDocument(path);
    }

    private async Task OpenDeferredDraftAsync(string path)
    {
        var draft = (await _state.GetRecoverableDraftsAsync()).FirstOrDefault(item => SamePath(item.FilePath, path));
        if (draft is not null)
        {
            var answer = await ChoiceDialog.ShowAsync(this, "Recover unsaved Markdown", "There is a deferred draft for this file."
                                                    , "Recover", "Discard draft", "Keep for later");
            if (answer == "Keep for later") return;
            if (answer == "Recover")
            {
                AddTab(DocumentSession.Recover(draft, (await _files.ReadAsync(path)).Text));
                _deferredDrafts.Remove(draft.DraftKey);
                _deferredDrafts.Remove(DocumentSession.FileDraftKey(path));
                return;
            }
            await _state.DeleteDraftAsync(draft.DraftKey);
            _deferredDrafts.Remove(draft.DraftKey);
        }
        _deferredDrafts.Remove(DocumentSession.FileDraftKey(path));
        await OpenAsync(path);
    }

    private async Task SaveAsync(EditorTab? tab
                               , bool       saveAs)
    {
        if (tab is null)
        {
            return;
        }

        if (!saveAs && tab.Session.Path is { } existing)
        {
            if (!File.Exists(existing))
            {
                await SaveAsync(tab, true);
                return;
            }

            ValidateMarkdownPath(existing);
            await CheckExternalAsync(existing);
            if (tab.Session.Conflict is not null)
            {
                return;
            }

            await _documents.SaveAsync(tab.Session);
        }
        else
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                                                                 {
                                                                     Title               = "Save Markdown"
                                                                   , DefaultExtension    = "md"
                                                                   , SuggestedFileName   = tab.Session.Path is null ? "Untitled.md" : Path.GetFileName(tab.Session.Path)
                                                                   , FileTypeChoices     = [MarkdownType]
                                                                   , ShowOverwritePrompt = true
                                                                 });
            if (file?.TryGetLocalPath() is not { } path)
            {
                return;
            }

            await SaveToAsync(tab, path);
        }

        SynchronizeEditorWithSavedText(tab);
        RefreshHeader(tab);
        WatchDocuments();
        RenderPreview();
        _status.Text = "Saved " + tab.Session.Path;
        RememberRecentDocument(tab.Session.Path!);
    }

    internal async Task SaveToAsync(EditorTab tab
                                  , string    path)
    {
        path = Path.GetFullPath(path);
        ValidateMarkdownPath(path);
        if (WorkspacePathBoundary.Contains(_paths.Root, path, true))
        {
            throw new IOException("Choose a location outside application state.");
        }

        if (Documents.Any(other => !ReferenceEquals(other, tab) && SamePath(other.Session.Path, path)))
        {
            throw new IOException("That destination is open in another tab.");
        }

        var previousReference = StreamReference(tab);
        if (SamePath(tab.Session.Path, path))
        {
            await _documents.SaveAsync(tab.Session);
        }
        else
        {
            await _documents.SaveAsAsync(tab.Session, path);
        }

        RemapWorkStreamReference(previousReference, StreamReference(tab));
        SynchronizeEditorWithSavedText(tab);
        RefreshHeader(tab);
        WatchDocuments();
    }

    private static void SynchronizeEditorWithSavedText(EditorTab tab)
    {
        if (string.Equals(tab.Editor.Text, tab.Session.Text, StringComparison.Ordinal))
        {
            return;
        }

        tab.Editor.Text = tab.Session.Text;
    }

    private async Task SaveAllAsync()
    {
        foreach (var tab in Documents.ToArray())
        {
            await SaveAsync(tab, false);
            if (tab.Session.IsDirty)
            {
                break;
            }
        }
    }

    private async Task<bool> ResolveDirtyAsync(EditorTab tab, bool stageDiscard = false)
    {
        if (!tab.Session.IsDirty)
        {
            return true;
        }

        var answer = await ChoiceDialog.ShowAsync(this
                                                , "Unsaved Markdown"
                                                , "Save changes to " + tab.Header.Title + " before closing?"
                                                , "Save"
                                                , "Discard changes"
                                                , "Cancel");
        if (answer == "Cancel")
        {
            return false;
        }

        if (answer == "Save")
        {
            await SaveAsync(tab, false);
            return !tab.Session.IsDirty;
        }

        if (!stageDiscard) await _state.DeleteDraftAsync(tab.Session.DraftKey);
        return true;
    }

    private static bool SamePath(string? first
                               , string  second)
    {
        return first is not null && Path.GetFullPath(first).Equals(Path.GetFullPath(second)
                                                                 , WorkspacePathBoundary.Comparison);
    }

    private static void ValidateMarkdownPath(string path)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is not ".md" and not ".markdown")
        {
            throw new IOException("Choose a .md or .markdown file.");
        }
    }
}
