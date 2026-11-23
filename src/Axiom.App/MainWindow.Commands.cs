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
    private Task _activeOperation = Task.CompletedTask;
    private readonly WorkbenchCommandRegistry _sharedCommands = new(Enum.GetNames<OptionalFeature>());
    private WorkbenchMenuBuilder _sharedMenuBuilder = null!;
    private WorkbenchCommandPresenter _sharedPresenter = null!;

    private Menu BuildMenu()
    {
        var menu = new Menu();
        _sharedMenuBuilder = new WorkbenchMenuBuilder(_sharedCommands);
        _sharedPresenter = new WorkbenchCommandPresenter(_sharedCommands);
        MenuItem Group(string label
                     , MenuItem? parent = null)
        {
            var group = new MenuItem { Header = label };
            if (parent is null) menu.Items.Add(group);
            else parent.Items.Add(group);
            return group;
        }

        void Item(MenuItem         group
                , string           commandId
                , string           label
                , Func<Task>       action
                , OptionalFeature? feature = null
                , bool             ownsBusy = true)
        {
            Func<Task> execute = ownsBusy ? () => RunAsync(action) : action;
            var title = label.Split("     ", StringSplitOptions.TrimEntries)[0];
            _sharedCommands.Register(new WorkbenchCommand(commandId
                                                       , title
                                                       , execute
                                                       , () => GetMenuAvailability(commandId, feature)
                                                       , feature?.ToString()
                                                       , () => _shortcutBindings.GetValueOrDefault(commandId)));
            _sharedMenuBuilder.AddAction(group, commandId);
        }

        var file = Group("_File");
        Item(file, "document.new", "New     Ctrl+N", () => NewAsync());
        Item(file, "document.open", "Open…     Ctrl+O", OpenPickerAsync);
        Item(file, "document.recent", "Recent documents…", ShowRecentDocumentsAsync);
        Item(file, "folder.open", "Open Workspace…", OpenFolderAsync);
        Item(file, "folder.filter", "Show filename filter     Ctrl+Shift+L", () =>
        {
            FileFilter.Show();
            return Task.CompletedTask;
        });
        Item(file, "folder.refresh", "Refresh Workspace", async () =>
        {
            if (_folder is { } root) await SetFolderAsync(root);
        });
        Item(file, "application.palette", "Command palette…     Ctrl+Shift+P", ShowCommandPaletteAsync, ownsBusy: false);
        foreach (var action in WorkbenchFileBatchActions.All)
        {
            if (HasMarkdownBatchAction(action, out var operation)) Item(file, action.CommandId, action.Kind + " selected items…", () => RunSelectedFolderItemsAsync(operation));
        }
        Item(file, "document.save", "Save     Ctrl+S", () => SaveAsync(Current, false));
        Item(file, "document.saveAs", "Save As…", () => SaveAsync(Current, true));
        Item(file, "document.saveAll", "Save all     Ctrl+Shift+S", SaveAllAsync);
        Item(file, "document.details", "Document details…", ShowDocumentDetailsAsync);
        Item(file, "document.import", "Import HTML or Word…"
           , ImportAsync
           , OptionalFeature.Import);
        Item(file, "document.templateUnsaved", "New unsaved file from template…"
           , CreateUnsavedFromTemplateAsync
           , OptionalFeature.Import);
        Item(file, "document.export", "Export…"
           , ExportAsync
           , OptionalFeature.Export);
        Item(file, "document.close", "Close document     Ctrl+W", () => CloseTabAsync(Current));
        Item(file, "application.exit", "Exit"
           , () =>
        {
            Close();
            return Task.CompletedTask;
        });
        var edit = Group("_Edit");
        Item(edit, "editor.undo", "Undo     Ctrl+Z"
           , () =>
        {
            Current?.Editor.Undo();
            return Task.CompletedTask;
        });
        Item(edit, "editor.redo", "Redo     Ctrl+Y"
           , () =>
        {
            Current?.Editor.Redo();
            return Task.CompletedTask;
        });
        Item(edit, "editor.cut", "Cut", () => EditCurrentAsync(editor => editor.Cut()));
        Item(edit, "editor.copy", "Copy", () => EditCurrentAsync(editor => editor.Copy()));
        Item(edit, "editor.paste", "Paste", () => EditCurrentAsync(editor => editor.Paste()));
        Item(edit, "editor.reviewPaste", "Review clipboard paste…", ReviewClipboardPasteAsync);
        Item(edit, "editor.selectAll", "Select all", () => EditCurrentAsync(editor => editor.SelectAll()));
        Item(edit, "editor.find", "Find and replace…     Ctrl+F", FindAsync);
        var format = Group("F_ormat");
        Item(format, "editor.insertSymbol", "Insert symbol or emoji…", InsertSymbolAsync);
        Item(format, "editor.insertImage", "Insert image…", InsertImageAsync, OptionalFeature.Import);
        Item(format, "editor.pasteImage", "Paste clipboard image", PasteImageAsync, OptionalFeature.Import);
        foreach (var contribution in WorkbenchMarkdownActions.All)
        {
            var kind = Enum.Parse<MarkdownEditKind>(contribution.Kind);
            Item(format, contribution.CommandId, contribution.Title, () =>
            {
                Format(kind);
                return Task.CompletedTask;
            });
        }
        var tools = Group("_Tools");
        Item(tools, "workspace.git", "Git changes…"
           , OpenGitAsync
           , OptionalFeature.Git);
        Item(tools, "document.history", "Document history…"
           , OpenHistoryAsync
           , OptionalFeature.Git);
        Item(tools, "workspace.historySetup", "Set up local Git history…"
           , InitializeGitAsync
           , OptionalFeature.Git);
        Item(tools, "document.checkpoint", "Checkpoint saved document…"
           , CheckpointAsync
           , OptionalFeature.Git);
        Item(tools, "workspace.terminal", "Embedded terminal…"
           , OpenTerminalAsync
           , OptionalFeature.Terminal);
        Item(tools, "application.policy", "Feature controls and policy…", FeatureSettingsAsync);
        Item(tools, "application.checkUpdate", "Check for updates…"
           , () => CheckUpdatesAsync(true)
           , OptionalFeature.Updates);
        Item(tools, "application.updateSettings", "Update settings…"
           , ConfigureUpdatesAsync
           , OptionalFeature.Updates);
        Item(tools, "application.applyUpdate", "Restart to apply downloaded update…"
           , ApplyUpdateAsync
           , OptionalFeature.Updates);
        var view = Group("_View");
        var layout = Group("Layout and focus", view);
        foreach (var mode in Enum.GetValues<FocusedViewMode>())
        {
            var title = mode == FocusedViewMode.Standard ? "Exit focused/full-screen view" : "Enter " + mode + " view";
            Item(layout, "view.mode." + mode.ToString().ToLowerInvariant(), title, () => SetFocusedViewAsync(mode));
        }
        Item(layout, "view.resetLayout", "Reset pane layout", ResetPaneLayoutAsync);
        Item(layout, "view.mode.compact", "Toggle compact workbench spacing", () =>
        {
            _preferences = _preferences with { CompactWorkbench = !_preferences.CompactWorkbench };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(layout, "view.split", "Split editor and preview", () =>
        {
            _viewMode.SelectedIndex = 0;
            return Task.CompletedTask;
        });
        Item(layout, "view.editor", "Editor only", () =>
        {
            _viewMode.SelectedIndex = 1;
            return Task.CompletedTask;
        });
        var navigation = Group("Navigation", view);
        Item(navigation, "view.contentSearch", "Search workspace contents", ShowContentSearchAsync, ownsBusy: false);
        Item(navigation, "document.structure", "Document structure…", ShowDocumentStructureAsync);
        Item(navigation, "navigation.back", "Navigate back", () => NavigateLocationHistoryAsync(false));
        Item(navigation, "navigation.forward", "Navigate forward", () => NavigateLocationHistoryAsync(true));
        Item(navigation, "navigation.nextTab", "Next document tab", () => CycleDocumentTabAsync(1));
        Item(navigation, "navigation.previousTab", "Previous document tab", () => CycleDocumentTabAsync(-1));
        Item(navigation, "document.tabLeft", "Move current tab left", () => MoveCurrentTabAsync(-1));
        Item(navigation, "document.tabRight", "Move current tab right", () => MoveCurrentTabAsync(1));
        var panels = Group("Panels", view);
        Item(panels, "view.fileActions", "Show or hide file actions", ToggleFileActionRowAsync);
        Item(panels, "view.outline", "Document outline", ToggleOutlineAsync);
        Item(panels, "view.navigator", "Show or hide file navigator", () =>
        {
            _preferences = _preferences with { ShowFileNavigator = !_preferences.ShowFileNavigator };
            ApplyPreferences();
            PersistPaneLayout();
            return Task.CompletedTask;
        });
        var reading = Group("Reading and preview", view);
        Item(reading, "view.reading", "Reading mode     Ctrl+Shift+R", ToggleReadingModeAsync);
        Item(reading, "view.scrollSync", "Toggle synchronized scrolling", TogglePreviewScrollAsync);
        Item(reading, "view.previewAtCaret", "Show preview at editor caret", PreviewAtCaretAsync);
        var editor = Group("Editor", view);
        Item(editor, "view.wordWrap", "Toggle word wrap", () =>
        {
            _preferences = _preferences with { WordWrap = !_preferences.WordWrap };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(editor, "view.fontLarger", "Larger editor font", () =>
        {
            _preferences = _preferences with { FontSize = Math.Min(40, _preferences.FontSize + 1) };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(editor, "view.fontSmaller", "Smaller editor font", () =>
        {
            _preferences = _preferences with { FontSize = Math.Max(8, _preferences.FontSize - 1) };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        var appearanceGroup = Group("Appearance and controls", view);
        Item(appearanceGroup, "application.settings", "Editor and appearance settings…", ShowEditorSettingsAsync);
        if (OperatingSystem.IsWindows()) Item(appearanceGroup, "application.explorerWorkspaceMenu", "Explorer workspace menu…", ConfigureExplorerWorkspaceMenuAsync);
        Item(appearanceGroup, "application.shortcuts", "Keyboard shortcuts…", ShowShortcutSettingsAsync);
        Item(appearanceGroup, "application.toolbar", "Customize toolbar…", CustomizeToolbarAsync);
        foreach (var appearance in Enum.GetValues<AppearancePreference>())
        {
            Item(appearanceGroup, "view.appearance." + appearance.ToString().ToLowerInvariant(), appearance + " theme", () =>
            {
                _preferences = _preferences with { Appearance = appearance };
                ApplyPreferences();
                return Task.CompletedTask;
            });
        }

        var help = Group("_Help");
        Item(help, "help.home", "Offline User Guide     F1", () => ShowHelpAsync(), ownsBusy: false);
        Item(help, "help.about", "About and local data"
           , async () => await ChoiceDialog.ShowAsync(this
                                                    , "Axiom Markdown"
                                                    , $"Axiom Markdown {ApplicationBuildIdentity.FromAssembly(typeof(MainWindow).Assembly).InformationalVersion}\nMarkdown editing with optional organization-controlled tools.\nLocal drafts, preferences and webview cache: {_paths.Root}\nThis edition has its own state and update feed.\nSee the repository User Guide and security review packet for policy and limitations."
                                                    , "OK"));
        Item(help, "help.diagnostics", "Diagnostics and local data…", ShowDiagnosticsAsync);
        return menu;
    }

    private Button ActionButton(string     label
                              , Func<Task> action)
    {
        var button = new Button
                     {
                         Content = label
                       , Margin  = new Thickness(0
                                               , 0
                                               , 6
                                               , 3)
                     };
        button.Click += async (_, _) => await RunAsync(action);
        return button;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || _closing)
        {
            return;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _activeOperation = completion.Task;
        _busy = true;
        _operationProgress.Show("Working…", null, false);
        try
        {
            RefreshFeatureMenus();
            await action();
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Cancelled; current work retained.";
        }
        catch (Exception error)
        {
            ShowOperationFailure(error.Message);
            await ChoiceDialog.ShowAsync(this
                                       , "Operation not completed"
                                       , error.Message
                                       , "OK");
        }
        finally
        {
            _operationProgress.Hide();
            _busy = false;
            completion.TrySetResult();
            RefreshFeatureMenus();
        }
    }

    private async Task WaitForCurrentOperationAsync()
    {
        while (_busy && !_closing)
        {
            await _activeOperation;
        }
    }

    private void RefreshFeatureMenus()
    {
        _toolRail.Refresh();
        RefreshFileActionRow();
        _sharedMenuBuilder?.Refresh();
        _sharedPresenter?.Refresh();
        if (_previewScrollSynchronization is { } synchronization && _toolbarControls.TryGetValue("view.scrollSync", out var toggle))
        {
            WorkbenchPreviewScrollPresentation.Apply(toggle, synchronization.Enabled);
            if (toggle is Avalonia.Controls.Primitives.ToggleButton checkedToggle)
            {
                checkedToggle.IsChecked = synchronization.Enabled;
                if (CreatePreviewScrollContext() is null)
                {
                    toggle.Opacity = 0.5;
                    ToolTip.SetTip(toggle, synchronization.Enabled
                        ? "Scroll synchronization is on; available in split editor and preview view"
                        : "Scroll synchronization is off; available in split editor and preview view");
                }
            }
        }
    }

    private WorkbenchCommandAvailability GetMenuAvailability(string commandId, OptionalFeature? feature)
    {
        if (commandId == "workspace.cancelSearch") return new(_contentSearchRunning, _contentSearchRunning ? null : "No local search is running.");
        if (_busy || _closing)
        {
            return new(false, "Wait for the current operation to finish.");
        }
        if (commandId.StartsWith("workspace.batch.", StringComparison.Ordinal)
            && Enum.TryParse<MarkdownBatchOperation>(commandId["workspace.batch.".Length..], true, out var batchOperation))
        {
            var targets = SelectedFolderItems().Select(node => new MarkdownBatchTarget(node.RelativePath, node.IsDocument)).ToArray();
            return BatchSelectionAvailability(batchOperation, _folder, targets);
        }
        if (feature is { } value)
        {
            var decision = FeatureAccess.Evaluate(value);
            if (!decision.Allowed)
            {
                return new(false, decision.Reason);
            }
        }
        if (commandId.StartsWith("editor.", StringComparison.Ordinal) && Current is not { })
        {
            return new(false, "Open a document first.");
        }
        return commandId switch
        {
            "view.previewAtCaret" => PreviewAtCaretAvailability()
          , "view.scrollSync" => CreatePreviewScrollContext() is not null
              ? WorkbenchCommandAvailability.Available
              : new(false, "Use split editor and preview view to synchronize scrolling.")
          , "workspace.search" => new(_folder is not null, _folder is not null ? null : "Open a workspace first.")
          , "navigation.searchResult" => new(_contentSearch.Results.SelectedItem is WorkspaceSearchResult, "Select a saved-text match first.")
          , "document.structure" => new(Current is not null, Current is not null ? null : "Open a document first.")
          , "document.details" => new(Current is not null, Current is not null ? null : "Open a document first.")
          , "navigation.back" => new(_locationHistory.CanNavigate(false), _locationHistory.CanNavigate(false) ? null : "No previous document location.")
          , "navigation.forward" => new(_locationHistory.CanNavigate(true), _locationHistory.CanNavigate(true) ? null : "No forward document location.")
          , "navigation.nextTab" or "navigation.previousTab" => new(_items.Count > 1, _items.Count > 1 ? null : "Open another document tab first.")
          , "document.tabLeft" => TabMovementAvailability(-1)
          , "document.tabRight" => TabMovementAvailability(1)
          , "folder.refresh" => new(_folder is not null, _folder is not null ? null : "Open a workspace first.")
          , "editor.cut"  => new(Current?.Editor.CanCut == true, Current?.Editor.CanCut == true ? null : "Select editable source text first.")
          , "editor.copy" => new(Current?.Editor.CanCopy == true, Current?.Editor.CanCopy == true ? null : "Select source text first.")
          , "editor.paste" => new(Current?.Editor.CanPaste == true, Current?.Editor.CanPaste == true ? null : "Clipboard text is unavailable.")
          , "editor.reviewPaste" => ImageInsertionAvailability()
          , "editor.undo" => new(Current?.Editor.CanUndo == true, Current?.Editor.CanUndo == true ? null : "No editor action to undo.")
          , "editor.redo" => new(Current?.Editor.CanRedo == true, Current?.Editor.CanRedo == true ? null : "No editor action to redo.")
          , "editor.insertSymbol" => SymbolAvailability()
          , "editor.insertImage" or "editor.pasteImage" => ImageInsertionAvailability()
          , _             => WorkbenchCommandAvailability.Available
        };
    }
}
