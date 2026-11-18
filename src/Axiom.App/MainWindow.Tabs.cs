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
    private Task NewAsync()
    {
        AddTab(_documents.NewDocument());
        return Task.CompletedTask;
    }

    private EditorTab AddTab(DocumentSession session)
    {
        var editor = new TextEditor
                     {
                         Text            = session.Text
                       , ShowLineNumbers = true
                       , WordWrap        = _preferences.WordWrap
                       , FontFamily      = new FontFamily("Cascadia Mono,Consolas,monospace")
                       , FontSize        = _preferences.FontSize
                       , Padding         = new Thickness(0
                                                       , 8)
                     };
        editor.Options.EnableHyperlinks      = false;
        editor.Options.EnableEmailHyperlinks = false;
        ApplyEditorColors(editor);
        WorkbenchEditorAppearance.Apply(editor, _preferences.FontSize, _preferences.WordWrap
                                      , new WorkbenchEditorValues(_preferences.HighlightCurrentLine, _preferences.ShowNonPrintingCharacters, _preferences.TabWidth));
        editor.TextArea.Caret.PositionChanged += (_, _) =>
        {
            if (ReferenceEquals(Current?.Editor, editor))
            {
                RefreshDocumentChrome();
            }
        };
        AutomationProperties.SetName(editor, "Markdown source editor");
        var tab = new EditorTab(session, editor);
        tab.CodeColorizer.Dark = WorkbenchAppearance.Resolve(_appearance.ToString(), ActualThemeVariant).IsDark;
        editor.TextArea.TextView.LineTransformers.Add(tab.CodeColorizer);
        editor.TextArea.TextView.BackgroundRenderers.Add(tab.SpellingUnderline);
        tab.Header = new WorkbenchTabHeader { Tag = tab };
        tab.Header.CloseRequested += async (_, _) => await RunAsync(() => CloseTabAsync(tab));
        tab.Header.ContextRequested += (_, eventArgs) =>
        {
            BuildTabContextMenu(tab).Open(tab.Header);
            eventArgs.Handled = true;
        };
        editor.TextChanged += (_, _) =>
        {
            if (_pendingLocationPreview is { } pending && ReferenceEquals(pending.Tab, tab)) _pendingLocationPreview = null;
            session.UpdateText(editor.Text);
            tab.CodeColorizer.Update([]);
            editor.TextArea.TextView.Redraw();
            ScheduleSpelling(tab);
            RefreshHeader(tab);
            RefreshDocumentChrome();
            if (ReferenceEquals(Current, tab))
            {
                _previewTimer.Stop();
                _previewTimer.Start();
            }
        };
        WireEditorContextMenu(tab);
        WireAuthoringInput(tab);
        _previewScrollSynchronization.Attach(editor);
        _items.Add(tab);
        ScheduleSpelling(tab);
        ApplyRememberedTabOrder();
        _tabs.SelectedItem = tab;
        RefreshHeader(tab);
        WatchDocuments();
        return tab;
    }

    private void ActivateCurrent()
    {
        _pendingLocationPreview = null;
        _previewScrollSynchronization?.Reset();
        if (!_cyclingTabSelection) _tabHistory.Cancel();
        _editorHost.Content     = Current?.Editor;
        _viewMode.SelectedIndex = (int)(Current?.ViewMode ?? WorkbenchDocumentViewMode.Split);
        ApplyView();
        RefreshOutline();
        RenderPreview();
        if (Current is { } tab)
        {
            RefreshCodeColoring(tab);
            RefreshHeader(tab);
            if (!_tabHistory.IsCycling) _tabHistory.Remember(tab, _items);
            _tabs.ScrollIntoView(tab);
            _editorHost.UpdateLayout();
            tab.Editor.TextArea.Focus();
            RevealActiveFolderDocument();
        }
    }

    private void RefreshHeader(EditorTab tab)
    {
        tab.Header.Description = tab.Session.Path ?? "Unsaved Markdown document";
        tab.Header.IdentityText = tab.Session.DocumentId is null ? "▤" : "◇";
        tab.Header.Title = (tab.Session.Path is { } path ? Path.GetFileName(path) : "Untitled") + (tab.Session.IsDirty ? " *" : "") + (tab.Session.Conflict is null ? "" : " ⚠");
        if (ReferenceEquals(Current, tab))
        {
            Title             = tab.Header.Title + " — Axiom Markdown";
            _windowTitle.Text = Title;
        }
    }

    private async Task CloseTabAsync(EditorTab? tab)
    {
        if (tab is null || !await ResolveDirtyAsync(tab))
        {
            return;
        }

        _tabHistory.Cancel();
        _previewScrollSynchronization.Detach(tab.Editor);
        tab.SpellingCancellation?.Cancel();
        tab.SpellingCancellation?.Dispose();
        _items.Remove(tab);
        await _state.DeleteDraftAsync(tab.Session.DraftKey);
        if (_items.Count == 0)
        {
            AddTab(_documents.NewDocument());
        }
        else if (_tabs.SelectedIndex < 0)
        {
            _tabs.SelectedIndex = 0;
        }

        WatchDocuments();
    }
}
