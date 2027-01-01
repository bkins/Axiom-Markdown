using Microsoft.Win32;
using System.Runtime.Versioning;

namespace Axiom.Infrastructure;

[SupportedOSPlatform("windows")]
public sealed class ExplorerWorkspaceMenu
{
    private const string KeyPath = @"Software\Classes\Directory\shell\Axiom.OpenWorkspace";
    private const string Owner = "Axiom.WorkspaceMenu.v1";

    private readonly string _keyPath;
    private readonly string _launcherPath;
    private readonly Action _installLauncher;

    public ExplorerWorkspaceMenu() : this(KeyPath, ExplorerWorkspaceLauncher.PathForUser, ExplorerWorkspaceLauncher.Install)
    {
    }

    internal ExplorerWorkspaceMenu(string keyPath, string launcherPath, Action installLauncher)
    {
        _keyPath = keyPath;
        _launcherPath = launcherPath;
        _installLauncher = installLauncher;
    }

    public string? ReadEdition()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        if (key is null) return null;
        EnsureOwned(key);
        return key.GetValue("Target") is string[] { Length: 3 } target ? target[0] : null;
    }

    public void SetEdition(string edition, string executable, string stateRoot)
    {
        if (edition is not ("Full" or "Markdown")) throw new ArgumentOutOfRangeException(nameof(edition));
        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
        {
            throw new IOException("The selected Axiom executable is unavailable.");
        }

        Update(() =>
        {
            using var existing = Registry.CurrentUser.OpenSubKey(_keyPath);
            if (existing is not null) EnsureOwned(existing);
            _installLauncher();
            var powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            using var key = Registry.CurrentUser.CreateSubKey(_keyPath);
            key.SetValue("AxiomOwner", Owner);
            key.SetValue("Target", new[] { edition, executable, Path.GetFullPath(stateRoot) }, RegistryValueKind.MultiString);
            key.SetValue("", "Open As Axiom Workspace");
            using var command = key.CreateSubKey("command");
            command.SetValue("", $"\"{powershell}\" -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \"{_launcherPath}\" \"%1\\.\"");
        });
    }

    public void Remove() => Update(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        if (key is null) return;
        EnsureOwned(key);
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath);
    });

    private static void EnsureOwned(RegistryKey key)
    {
        if (!string.Equals(key.GetValue("AxiomOwner") as string, Owner, StringComparison.Ordinal))
        {
            throw new IOException("An existing Explorer command is not owned by this Axiom integration.");
        }
    }

    private static void Update(Action change)
    {
        using var mutex = new Mutex(false, @"Local\Axiom.ExplorerWorkspaceMenu");
        var acquired = false;
        try
        {
            try { acquired = mutex.WaitOne(TimeSpan.FromSeconds(2)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new IOException("Another Axiom window is updating this Explorer command. Try again.");
            change();
        }
        finally
        {
            if (acquired) mutex.ReleaseMutex();
        }
    }
}