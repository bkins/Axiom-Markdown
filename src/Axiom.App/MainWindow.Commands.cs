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
    private readonly WorkbenchCommandRegistry _sharedCommands = new(Enum.GetNames<OptionalFeature>());
    private WorkbenchMenuBuilder _sharedMenuBuilder = null!;

    private Menu BuildMenu()
    {
        var menu = new Menu();
        _sharedMenuBuilder = new WorkbenchMenuBuilder(_sharedCommands);
        MenuItem Group(string label)
        {
            var group = new MenuItem { Header = label };
            menu.Items.Add(group);
            return group;
        }

        void Item(MenuItem         group
                , string           commandId
                , string           label
                , Func<Task>       action
                , OptionalFeature? feature = null)
        {
            _sharedCommands.Register(new WorkbenchCommand(commandId
                                                       , label
                                                       , () => RunAsync(action)
                                                       , () => GetMenuAvailability(feature)
                                                       , feature?.ToString()));
            _sharedMenuBuilder.AddAction(group, commandId);
        }

        var file = Group("_File");
        Item(file, "document.new", "New     Ctrl+N", () => NewAsync());
        Item(file, "document.open", "Open…     Ctrl+O", OpenPickerAsync);
        Item(file, "folder.open", "Open folder…", OpenFolderAsync);
        Item(file, "document.save", "Save     Ctrl+S", () => SaveAsync(Current, false));
        Item(file, "document.saveAs", "Save As…", () => SaveAsync(Current, true));
        Item(file, "document.saveAll", "Save all     Ctrl+Shift+S", SaveAllAsync);
        Item(file, "document.import", "Import HTML or Word…"
           , ImportAsync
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
        Item(edit, "editor.find", "Find and replace…     Ctrl+F", FindAsync);
        var format = Group("F_ormat");
        foreach (var(label, kind)in new[]
        {
            ("Bold", MarkdownEditKind.Bold)
          , ("Italic", MarkdownEditKind.Italic)
          , ("Heading 1", MarkdownEditKind.Heading1)
          , ("Heading 2", MarkdownEditKind.Heading2)
          , ("Bulleted list", MarkdownEditKind.UnorderedList)
          , ("Numbered list", MarkdownEditKind.OrderedList)
          , ("Task list", MarkdownEditKind.TaskList)
          , ("Link", MarkdownEditKind.Link)
          , ("Code block", MarkdownEditKind.FencedCode)
          , ("Table", MarkdownEditKind.Table)
          , ("Hard line break", MarkdownEditKind.HardBreak)
        }

        )
            Item(format
               , "editor.format." + kind.ToString().ToLowerInvariant()
               , label
               , () =>
            {
                Format(kind);
                return Task.CompletedTask;
            });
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
        Item(tools, "application.applyUpdate", "Restart to apply downloaded update…"
           , ApplyUpdateAsync
           , OptionalFeature.Updates);
        var view = Group("_View");
        Item(view, "application.settings", "Editor and appearance settings…", ShowEditorSettingsAsync);
        Item(view, "application.toolbar", "Customize toolbar…", CustomizeToolbarAsync);
        Item(view, "view.reading", "Reading mode     Ctrl+Shift+R", ToggleReadingModeAsync);
        Item(view, "view.outline", "Document outline", ToggleOutlineAsync);
        Item(view, "view.navigator", "Show or hide file navigator"
           , () =>
        {
            _preferences = _preferences with

            {
                ShowFileNavigator = !_preferences.ShowFileNavigator
            };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(view, "view.split", "Split editor and preview"
           , () =>
        {
            _viewMode.SelectedIndex = 0;
            return Task.CompletedTask;
        });
        Item(view, "view.editor", "Editor only"
           , () =>
        {
            _viewMode.SelectedIndex = 1;
            return Task.CompletedTask;
        });
        Item(view, "view.wordWrap", "Toggle word wrap"
           , () =>
        {
            _preferences = _preferences with

            {
                WordWrap = !_preferences.WordWrap
            };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(view, "view.fontLarger", "Larger editor font"
           , () =>
        {
            _preferences = _preferences with

            {
                FontSize = Math.Min(32
                                  , _preferences.FontSize + 1)
            };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        Item(view, "view.fontSmaller", "Smaller editor font"
           , () =>
        {
            _preferences = _preferences with

            {
                FontSize = Math.Max(10
                                  , _preferences.FontSize - 1)
            };
            ApplyPreferences();
            return Task.CompletedTask;
        });
        foreach (var appearance in Enum.GetValues<AppearancePreference>())
        {
            Item(view
               , "view.appearance." + appearance.ToString().ToLowerInvariant()
               , appearance + " theme"
               , () =>
            {
                _preferences = _preferences with

                {
                    Appearance = appearance
                };
                ApplyPreferences();
                return Task.CompletedTask;
            });
        }

        var help = Group("_Help");
        Item(help, "help.about", "About and local data"
           , async () => await ChoiceDialog.ShowAsync(this
                                                    , "Axiom Markdown"
                                                    , $"Axiom Markdown {ApplicationBuildIdentity.FromAssembly(typeof(MainWindow).Assembly).InformationalVersion}\nMarkdown editing with optional organization-controlled tools.\nLocal drafts, preferences and webview cache: {_paths.Root}\nThis edition has its own state and update feed.\nSee the repository User Guide and security review packet for policy and limitations."
                                                    , "OK"));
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

        _busy = true;
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Cancelled; current work retained.";
        }
        catch (Exception error)
        {
            _status.Text = error.Message;
            await ChoiceDialog.ShowAsync(this
                                       , "Operation not completed"
                                       , error.Message
                                       , "OK");
        }
        finally
        {
            _busy = false;
        }
    }

    private void RefreshFeatureMenus()
    {
        _sharedMenuBuilder.Refresh();
    }

    private static WorkbenchCommandAvailability GetMenuAvailability(OptionalFeature? feature)
    {
        if (feature is not { } value)
        {
            return WorkbenchCommandAvailability.Available;
        }

        var decision = FeatureAccess.Evaluate(value);
        return new WorkbenchCommandAvailability(decision.Allowed, decision.Reason);
    }
}
