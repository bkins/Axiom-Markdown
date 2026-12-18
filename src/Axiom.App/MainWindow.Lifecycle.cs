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
    private async Task InitializeAsync()
    {
        await _state.InitializeAsync();
        await _workspacePinStore.InitializeAsync();
        _sessionId = await _state.BeginSessionAsync();
        try
        {
            _preferences = new EditorPreferencesStore(_paths.Root).Load();
        }
        catch (Exception error)
        {
            _status.Text = "Default editor preferences used: " + error.Message;
        }

        LoadPaneLayout();
        InitializeTabOrder();
        InitializeShortcutBindings();
        ApplyPreferences(save: false);
        await Dispatcher.UIThread.InvokeAsync(FitInitialWindowToScreen, DispatcherPriority.Loaded);
        ActualThemeVariantChanged += (_, _) => ApplyPreferences(save: false);
        foreach (var draft in await _state.GetRecoverableDraftsAsync())
        {
            var answer = await ChoiceDialog.ShowAsync(this
                                                    , "Recover unsaved Markdown"
                                                    , $"Recover changes from {draft.FilePath ?? "an unsaved document"}? Your saved file will not be changed."
                                                    , "Recover"
                                                    , "Discard draft"
                                                    , "Keep for later");
            if (answer == "Discard draft")
            {
                await _state.DeleteDraftAsync(draft.DraftKey);
                continue;
            }

            if (answer != "Recover")
            {
                _deferredDrafts.Add(draft.DraftKey);
                if (draft.FilePath is { } deferredPath) _deferredDrafts.Add(DocumentSession.FileDraftKey(deferredPath));
                continue;
            }

            var saved = draft.FilePath is { } path && File.Exists(path) ? (await _files.ReadAsync(path)).Text : "";
            AddTab(DocumentSession.Recover(draft, saved));
        }

        if (Program.StartupDocument is { } startup)
        {
            await OpenAsync(startup);
        }

        if (_items.Count == 0)
        {
            AddTab(_documents.NewDocument());
        }

        _protectTimer.Start();
        RefreshFeatureMenus();
        _startupReady = true;
        if (Program.WorkStreamProbeRoot is { } workStreamProbe)
        {
            Dispatcher.UIThread.Post(async () => await VerifyWorkStreamsAsync(workStreamProbe));
            return;
        }
        if (WorkspaceActivationProbe.Root is not null)
        {
            Dispatcher.UIThread.Post(async () => await VerifyWorkspaceActivationAsync());
            return;
        }
        if (Program.WorkspacePinProbeRoot is { } workspacePinProbe)
        {
            Dispatcher.UIThread.Post(async () => await WorkspacePinReviewProbe.RunAsync(this, workspacePinProbe));
            return;
        }
        if (Program.ClipboardReadProbeRoot is { } clipboardReadProbe)
        {
            Dispatcher.UIThread.Post(async () => await ClipboardReadProbe.RunAsync(this, clipboardReadProbe));
            return;
        }
        if (Program.EditorContextProbeRoot is { } editorContextProbe)
        {
            Dispatcher.UIThread.Post(async () => await EditorContextReviewProbe.RunAsync(this, editorContextProbe));
            return;
        }
        if (Program.FolderOutlineProbeRoot is { } folderOutlineProbe)
        {
            Dispatcher.UIThread.Post(async () => await FolderOutlineReviewProbe.RunAsync(this, folderOutlineProbe));
            return;
        }
        if (Program.FileTransferProbeRoot is { } fileTransferProbe)
        {
            Dispatcher.UIThread.Post(async () => await FileTransferReviewProbe.RunAsync(this, fileTransferProbe));
            return;
        }
        if (Program.MultiSelectionProbeRoot is { } multiSelectionProbe)
        {
            Dispatcher.UIThread.Post(async () => await MultiSelectionReviewProbe.RunAsync(this, multiSelectionProbe));
            return;
        }
        if (Program.TabFolderProbeRoot is { } tabFolderProbe)
        {
            Dispatcher.UIThread.Post(async () => await TabFolderReviewProbe.RunAsync(this, tabFolderProbe));
            return;
        }
        if (Program.ToolRailProbeRoot is { } toolRailProbe)
        {
            Dispatcher.UIThread.Post(async () => await ToolRailReviewProbe.RunAsync(this, toolRailProbe));
            return;
        }
        if (Program.FileActionsProbeRoot is { } fileActionsProbe)
        {
            Dispatcher.UIThread.Post(async () => await FileActionsReviewProbe.RunAsync(this, fileActionsProbe));
            return;
        }
        if (Program.FocusedViewsProbeRoot is { } focusedViewsProbe)
        {
            Dispatcher.UIThread.Post(async () => await FocusedViewsReviewProbe.RunAsync(this, focusedViewsProbe));
            return;
        }
        if (Program.PaneLayoutProbeRoot is { } paneLayoutProbe)
        {
            Dispatcher.UIThread.Post(async () => await PaneLayoutReviewProbe.RunAsync(this, paneLayoutProbe, Program.PaneLayoutProbeRestart));
            return;
        }
        if (Program.DensityProbeRoot is { } densityProbe)
        {
            Dispatcher.UIThread.Post(async () => await DensityReviewProbe.RunAsync(this, densityProbe));
            return;
        }
        if (Program.ContentSearchProbeRoot is { } contentSearchProbe)
        {
            Dispatcher.UIThread.Post(async () => await ContentSearchReviewProbe.RunAsync(this, contentSearchProbe));
            return;
        }
        if (Program.StructureProbeRoot is { } structureProbe)
        {
            Dispatcher.UIThread.Post(async () => await StructureReviewProbe.RunAsync(this, structureProbe));
            return;
        }
        if (Program.LocalLinksProbeRoot is { } localLinksProbe)
        {
            Dispatcher.UIThread.Post(async () => await LocalLinksReviewProbe.RunAsync(this, localLinksProbe));
            return;
        }
        if (Program.LocationHistoryProbeRoot is { } locationHistoryProbe)
        {
            Dispatcher.UIThread.Post(async () => await LocationHistoryReviewProbe.RunAsync(this, locationHistoryProbe));
            return;
        }
        if (Program.ScrollSyncProbeRoot is { } scrollSyncProbe)
        {
            Dispatcher.UIThread.Post(async () => await ScrollSyncReviewProbe.RunAsync(this, scrollSyncProbe));
            return;
        }
        if (Program.UiFollowUpProbeRoot is { } uiFollowUpProbe)
        {
            Dispatcher.UIThread.Post(async () => await UiFollowUpReviewProbe.RunAsync(this, uiFollowUpProbe));
            return;
        }
        if (Program.PreviewTaskProbeRoot is { } previewTaskProbe)
        {
            Dispatcher.UIThread.Post(async () => await PreviewTaskReviewProbe.RunAsync(this, previewTaskProbe));
            return;
        }
        if (Program.PreviewLocationProbeRoot is { } previewLocationProbe)
        {
            Dispatcher.UIThread.Post(async () => await PreviewLocationReviewProbe.RunAsync(this, previewLocationProbe));
            return;
        }
        if (Program.PreviewSettingsProbeRoot is { } previewSettingsProbe)
        {
            Dispatcher.UIThread.Post(async () => await PreviewSettingsReviewProbe.RunAsync(this, previewSettingsProbe));
            return;
        }
        if (Program.SymbolProbeRoot is { } symbolProbe)
        {
            Dispatcher.UIThread.Post(async () => await SymbolReviewProbe.RunAsync(this, symbolProbe));
            return;
        }
        if (Program.EditorOptionsProbeRoot is { } editorOptionsProbe)
        {
            Dispatcher.UIThread.Post(async () => await EditorOptionsReviewProbe.RunAsync(this, editorOptionsProbe));
            return;
        }
        if (Program.HelpProbeRoot is { } helpProbe)
        {
            Dispatcher.UIThread.Post(async () => await HelpReviewProbe.RunAsync(this, helpProbe));
            return;
        }
        if (Program.AuthoringProbeRoot is { } authoringProbe)
        {
            Dispatcher.UIThread.Post(async () => await AuthoringReviewProbe.RunAsync(this, authoringProbe));
            return;
        }
        if (Program.NavigationProbeRoot is { } navigationProbe)
        {
            Dispatcher.UIThread.Post(async () => await NavigationReviewProbe.RunAsync(this, navigationProbe));
            return;
        }
        if (Program.RecentProbeRoot is { } recentProbe)
        {
            Dispatcher.UIThread.Post(async () => await RecentReviewProbe.RunAsync(this, recentProbe));
            return;
        }
        if (Program.TabProbeRoot is { } tabProbe)
        {
            Dispatcher.UIThread.Post(async () => await TabReviewProbe.RunAsync(this, tabProbe));
            return;
        }
        if (Program.ShortcutProbeRoot is { } shortcutProbe)
        {
            Dispatcher.UIThread.Post(async () => await ShortcutReviewProbe.RunAsync(this, shortcutProbe));
            return;
        }
        if (Program.PaletteProbeRoot is { } paletteProbe)
        {
            Dispatcher.UIThread.Post(async () => await PaletteReviewProbe.RunAsync(this, paletteProbe));
            return;
        }
        if (Program.ProbeRoot is { } probe)
        {
            Dispatcher.UIThread.Post(async () => await ReviewProbe.RunAsync(this, probe));
            return;
        }

        if (FeatureAccess.Evaluate(OptionalFeature.Updates).Allowed)
        {
            _ = CheckUpdatesAsync(false);
        }

        _updateTimer.Start();
    }

    private async void OnClosing(object?                sender
                               , WindowClosingEventArgs args)
    {
        if (_approvedClose)
        {
            return;
        }

        args.Cancel = true;
        if (_closing || _busy)
        {
            return;
        }

        _closing = true;
        try
        {
            foreach (var tab in Documents.ToArray())
            {
                if (!await ResolveDirtyAsync(tab, stageDiscard: true))
                {
                    return;
                }
            }

            await SaveWorkStreamEditsAsync();
            _protectTimer.Stop();
            while (_protecting)
            {
                await Task.Delay(20);
            }

            foreach (var tab in Documents)
            {
                await _state.DeleteDraftAsync(tab.Session.DraftKey);
            }

            if (_sessionId is { } id)
            {
                await _state.EndSessionAsync(id, true);
            }

            _approvedClose = true;
            Close();
        }
        catch (Exception error)
        {
            _status.Text = "Close cancelled: " + error.Message;
        }
        finally
        {
            _closing = false;
            if (!_approvedClose)
            {
                _protectTimer.Start();
            }
        }
    }

    private async Task ProtectAndCheckPolicyAsync()
    {
        if (_protecting || _closing || _busy)
        {
            return;
        }

        _protecting = true;
        try
        {
            RefreshFeatureMenus();
            foreach (var tab in Documents.ToArray())
            {
                if (!_deferredDrafts.Contains(tab.Session.DraftKey)) await _documents.ProtectAsync(tab.Session);
            }

            if (!_busy) await SaveWorkStreamEditsAsync();
            _recoveryStatus.Text = "Recovery active";
            if (!FeatureAccess.Evaluate(OptionalFeature.Updates).Allowed)
            {
                _updateCancellation?.Cancel();
            }

            if (!FeatureAccess.Evaluate(OptionalFeature.RemoteContent).Allowed && Documents.Any(tab => tab.RemoteImages.Count > 0))
            {
                foreach (var tab in Documents)
                {
                    tab.RemoteImages.Clear();
                }

                RenderPreview();
            }

            if (!FeatureAccess.Evaluate(OptionalFeature.Terminal).Allowed)
            {
                foreach (var terminal in _terminals.ToArray())
                {
                    await terminal.View.DisposeAsync();
                    terminal.Window.Close();
                }
            }

            if (!FeatureAccess.Evaluate(OptionalFeature.Git).Allowed)
            {
                foreach (var git in _gitWindows.ToArray())
                {
                    git.View.CancelOperation();
                    git.Window.Close();
                }
            }
        }
        catch (Exception error)
        {
            _status.Text         = "Recovery/policy check failed: " + error.Message;
            _recoveryStatus.Text = "Recovery/policy needs attention";
        }
        finally
        {
            _protecting = false;
        }
    }

    private void WireLifecycleEvents()
    {
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();
            if (Current is { } tab) RefreshCodeColoring(tab);
            RefreshOutline();
            RenderPreview();
        };
        _protectTimer.Tick += async (_, _) =>
        {
            if (!_busy)
            {
                await ProtectAndCheckPolicyAsync();
                await DrainExternalOpensAsync();
            }
        };
        _updateTimer.Tick += async (_, _) =>
        {
            if (!_busy && !_closing)
            {
                await CheckUpdatesAsync(false);
            }
        };
        _monitor.Changed += (_, path) => Dispatcher.UIThread.Post(async () => await RunAsync(() => CheckExternalAsync(path)));
        _monitor.Renamed += (_, pair) => Dispatcher.UIThread.Post(async () => await RunAsync(() => HandleRenameAsync(pair.OldPath
                                                                                                                   , pair.NewPath)));
        Activated += async (_, _) =>
        {
            if (_sessionId is not null)
            {
                foreach (var path in Documents.Select(tab => tab.Session.Path).OfType<string>().ToArray())
                {
                    await RunAsync(() => CheckExternalAsync(path));
                }
            }
        };
        AddHandler(KeyDownEvent, OnKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnContextMenuKeyUp, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnMenuKeyUp, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnTabCycleKeyUp, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        Deactivated += async (_, _) =>
        {
            _keyboardContextTarget = null;
            await QueueTabCycleAsync(null);
        };
        Closing += OnClosing;
        Closed += async (_, _) =>
        {
            _lifetime.Cancel();
            _updateCancellation?.Cancel();
            _protectTimer.Stop();
            _previewTimer.Stop();
            _updateTimer.Stop();
            _monitor.Dispose();
            _html.Dispose();
            foreach (var terminal in _terminals.ToArray())
            {
                await terminal.View.DisposeAsync();
                terminal.Window.Close();
            }

            foreach (var git in _gitWindows.ToArray())
            {
                git.Window.Close();
            }
        };
        Opened += async (_, _) => await RunAsync(InitializeAsync);
    }
}
