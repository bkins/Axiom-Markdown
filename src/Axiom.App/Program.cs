using Avalonia;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

internal static class Program
{
    internal static string? WorkStreamProbeRoot { get; private set; }
    internal static string? StartupDocument { get; private set; }
    internal static string? ProbeRoot { get; private set; }
    internal static string? PaletteProbeRoot { get; private set; }
    internal static string? ShortcutProbeRoot { get; private set; }
    internal static string? TabProbeRoot { get; private set; }
    internal static string? RecentProbeRoot { get; private set; }
    internal static string? NavigationProbeRoot { get; private set; }
    internal static string? WorkspacePinProbeRoot { get; private set; }
    internal static string? AuthoringProbeRoot { get; private set; }
    internal static string? HelpProbeRoot { get; private set; }
    internal static string? EditorOptionsProbeRoot { get; private set; }
    internal static string? SymbolProbeRoot { get; private set; }
    internal static string? PreviewSettingsProbeRoot { get; private set; }
    internal static string? PreviewLocationProbeRoot { get; private set; }
    internal static string? PreviewTaskProbeRoot { get; private set; }
    internal static string? ScrollSyncProbeRoot { get; private set; }
    internal static string? LocationHistoryProbeRoot { get; private set; }
    internal static string? LocalLinksProbeRoot { get; private set; }
    internal static string? StructureProbeRoot { get; private set; }
    internal static string? ContentSearchProbeRoot { get; private set; }
    internal static string? DensityProbeRoot { get; private set; }
    internal static string? PaneLayoutProbeRoot { get; private set; }
    internal static string? MultiSelectionProbeRoot { get; private set; }
    internal static string? FileTransferProbeRoot { get; private set; }
    internal static string? FolderOutlineProbeRoot { get; private set; }
    internal static string? EditorContextProbeRoot { get; private set; }
    internal static string? ClipboardReadProbeRoot { get; private set; }
    internal static string? TabFolderProbeRoot { get; private set; }
    internal static string? ToolRailProbeRoot { get; private set; }
    internal static string? FileActionsProbeRoot { get; private set; }
    internal static string? FocusedViewsProbeRoot { get; private set; }
    internal static string? UiFollowUpProbeRoot { get; private set; }
    internal static bool PaneLayoutProbeRestart { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--work-stream-probe")
        {
            WorkStreamProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(WorkStreamProbeRoot)) throw new IOException("Choose a fresh work-stream evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(WorkStreamProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--ui-follow-up-probe")
        {
            UiFollowUpProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(UiFollowUpProbeRoot)) throw new IOException("Choose a fresh UI follow-up evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(UiFollowUpProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--workspace-pin-probe")
        {
            WorkspacePinProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(WorkspacePinProbeRoot)) throw new IOException("Choose a fresh workspace-pin evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(WorkspacePinProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--preview-task-probe")
        {
            PreviewTaskProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(PreviewTaskProbeRoot)) throw new IOException("Choose a fresh preview-task evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(PreviewTaskProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--clipboard-read-probe")
        {
            ClipboardReadProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(ClipboardReadProbeRoot)) throw new IOException("Choose a fresh clipboard-read evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ClipboardReadProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--editor-context-probe")
        {
            EditorContextProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(EditorContextProbeRoot)) throw new IOException("Choose a fresh editor-context evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(EditorContextProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--folder-outline-probe")
        {
            FolderOutlineProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(FolderOutlineProbeRoot)) throw new IOException("Choose a fresh folder-outline evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(FolderOutlineProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--file-transfer-probe")
        {
            FileTransferProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(FileTransferProbeRoot)) throw new IOException("Choose a fresh file-transfer evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(FileTransferProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--multi-selection-probe")
        {
            MultiSelectionProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(MultiSelectionProbeRoot)) throw new IOException("Choose a fresh multi-selection evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(MultiSelectionProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--tab-folder-probe")
        {
            TabFolderProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(TabFolderProbeRoot)) throw new IOException("Choose a fresh tab-folder evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(TabFolderProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--tool-rail-probe")
        {
            ToolRailProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(ToolRailProbeRoot)) throw new IOException("Choose a fresh tool-rail evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ToolRailProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--file-actions-probe")
        {
            FileActionsProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(FileActionsProbeRoot)) throw new IOException("Choose a fresh file-action evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(FileActionsProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--focused-views-probe")
        {
            FocusedViewsProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(FocusedViewsProbeRoot)) throw new IOException("Choose a fresh focused-view evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(FocusedViewsProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] is "--pane-layout-probe" or "--pane-layout-restart-probe")
        {
            PaneLayoutProbeRoot = Path.GetFullPath(args[1]);
            PaneLayoutProbeRestart = args[0] == "--pane-layout-restart-probe";
            if (!PaneLayoutProbeRestart && Directory.Exists(PaneLayoutProbeRoot)) throw new IOException("Choose a fresh pane-layout evidence directory.");
            if (PaneLayoutProbeRestart)
            {
                var completed = Path.Combine(PaneLayoutProbeRoot, "phase-one.json");
                var expected = Path.Combine(PaneLayoutProbeRoot, "expected-layout.json");
                var result = Path.Combine(PaneLayoutProbeRoot, "phase-two.json");
                var failure = Path.Combine(PaneLayoutProbeRoot, "phase-two-failure.txt");
                if (!File.Exists(completed) || !File.Exists(expected)) throw new IOException("Pane restart requires completed owned phase-one evidence.");
                if (File.Exists(result) || File.Exists(failure)) throw new IOException("Pane restart evidence already exists; choose a fresh phase-one directory.");
                using var evidence = System.Text.Json.JsonDocument.Parse(File.ReadAllText(completed));
                if (!evidence.RootElement.GetProperty("Passed").GetBoolean()) throw new IOException("Pane restart requires passing phase-one evidence.");
            }
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(PaneLayoutProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--density-probe")
        {
            DensityProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(DensityProbeRoot)) throw new IOException("Choose a fresh density evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(DensityProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--content-search-probe")
        {
            ContentSearchProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(ContentSearchProbeRoot)) throw new IOException("Choose a fresh content-search evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ContentSearchProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--structure-probe")
        {
            StructureProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(StructureProbeRoot)) throw new IOException("Choose a fresh structure evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(StructureProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--local-links-probe")
        {
            LocalLinksProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(LocalLinksProbeRoot)) throw new IOException("Choose a fresh local-link evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(LocalLinksProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--location-history-probe")
        {
            LocationHistoryProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(LocationHistoryProbeRoot)) throw new IOException("Choose a fresh location-history evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(LocationHistoryProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--scroll-sync-probe")
        {
            ScrollSyncProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(ScrollSyncProbeRoot)) throw new IOException("Choose a fresh synchronized-scroll evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ScrollSyncProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--preview-location-probe")
        {
            PreviewLocationProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(PreviewLocationProbeRoot)) throw new IOException("Choose a fresh preview-location evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(PreviewLocationProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--preview-settings-probe")
        {
            PreviewSettingsProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(PreviewSettingsProbeRoot)) throw new IOException("Choose a fresh preview-settings evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(PreviewSettingsProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--symbol-probe")
        {
            SymbolProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(SymbolProbeRoot)) throw new IOException("Choose a fresh symbol evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(SymbolProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--editor-options-probe")
        {
            EditorOptionsProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(EditorOptionsProbeRoot)) throw new IOException("Choose a fresh editor-options evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(EditorOptionsProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--help-probe")
        {
            HelpProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(HelpProbeRoot)) throw new IOException("Choose a fresh offline-Help evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(HelpProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--authoring-probe")
        {
            AuthoringProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(AuthoringProbeRoot)) throw new IOException("Choose a fresh authoring-input evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(AuthoringProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--navigation-probe")
        {
            NavigationProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(NavigationProbeRoot)) throw new IOException("Choose a fresh file-navigation evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(NavigationProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--recent-probe")
        {
            RecentProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(RecentProbeRoot)) throw new IOException("Choose a fresh recent-document evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(RecentProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--tab-probe")
        {
            TabProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(TabProbeRoot)) throw new IOException("Choose a fresh tab evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(TabProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--shortcut-probe")
        {
            ShortcutProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(ShortcutProbeRoot)) throw new IOException("Choose a fresh shortcut evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ShortcutProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--palette-probe")
        {
            PaletteProbeRoot = Path.GetFullPath(args[1]);
            if (Directory.Exists(PaletteProbeRoot)) throw new IOException("Choose a fresh palette evidence directory.");
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(PaletteProbeRoot, "state"));
        }
        if (args.Length == 2 && args[0] == "--review-probe")
        {
            ProbeRoot = Path.GetFullPath(args[1]);
            Environment.SetEnvironmentVariable("AXIOM_MARKDOWN_STATE_ROOT", Path.Combine(ProbeRoot, "state"));
        }

        if (args is ["--workspace-activation-probe", var probeRoot, _])
        {
            WorkspaceActivationProbe.Configure(probeRoot, "AXIOM_MARKDOWN_STATE_ROOT");
        }

        var paths = new AppDataPaths();
        AppDomain.CurrentDomain.UnhandledException += (_, failure) =>
        {
            Directory.CreateDirectory(paths.Root);
            File.WriteAllText(Path.Combine(paths.Root, "unhandled-error.txt"), failure.ExceptionObject.ToString());
        };
        var policy = new FeaturePolicyStore(paths.Root);
        FeatureAccess.Initialize(policy.Evaluate);
        Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
        if (args.Length == 1 && !args[0].StartsWith('-'))
        {
            StartupDocument = Path.GetFullPath(args[0]);
        }

        string? workspaceRequest = null;
        if (args is ["--workspace-activation-probe", var evidenceRoot, var initialWorkspace])
        {
            if (!WorkspaceActivation.TryGetFolder(WorkspaceActivation.Encode(initialWorkspace), out var probeFolder))
            {
                return 2;
            }

            workspaceRequest = WorkspaceActivation.Encode(probeFolder);
        }
        if (args.FirstOrDefault() == WorkspaceActivation.Option)
        {
            if (args.Length != 2 ||
                !WorkspaceActivation.TryGetFolder(WorkspaceActivation.Encode(args[1]), out var folder))
            {
                return 2;
            }

            workspaceRequest = WorkspaceActivation.Encode(folder);
        }

        using var instance = new SingleInstanceCoordinator(paths.Root
                                                         , ApplicationBuildIdentity.FromAssembly(typeof(Program).Assembly).InformationalVersion);
        if (!instance.IsPrimary)
        {
            return instance.ForwardAsync(workspaceRequest ?? StartupDocument).GetAwaiter().GetResult() ? 0 : 2;
        }

        if (workspaceRequest is not null) App.RequestActivation(workspaceRequest);
        instance.Listen(App.RequestActivation);
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
