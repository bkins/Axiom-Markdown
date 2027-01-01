namespace Axiom.Infrastructure;

internal static class ExplorerWorkspaceLauncher
{
    internal static string PathForUser => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AxiomWorkspaceMenu", "Open-AxiomWorkspace.ps1");

    internal static void Install()
    {
        var path = PathForUser;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path) && File.ReadAllText(path) == Script) return;

        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, Script);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private const string Script = """
        param([Parameter(Mandatory)][string]$Folder)
        $ErrorActionPreference = 'Stop'
        try {
            $key = Get-Item -LiteralPath 'HKCU:\Software\Classes\Directory\shell\Axiom.OpenWorkspace'
            if ($key.GetValue('AxiomOwner') -ne 'Axiom.WorkspaceMenu.v1') {
                throw 'Axiom does not own this Explorer command.'
            }
            $target = $key.GetValue('Target')
            if ($target -isnot [string[]] -or $target.Count -ne 3) {
                throw 'No Axiom edition is selected. Open the edition you want and select it in Explorer workspace menu settings.'
            }
            $edition, $executable, $stateRoot = $target
            if ($edition -notin 'Full','Markdown' -or !$executable -or
                ![IO.Path]::IsPathRooted($executable) -or
                !(Test-Path -LiteralPath $executable -PathType Leaf)) {
                throw "The selected Axiom edition ($edition) is unavailable. Open the edition you want and select it in Explorer workspace menu settings."
            }
            if (!(Test-Path -LiteralPath $Folder -PathType Container)) {
                throw 'The selected folder is unavailable.'
            }
            if (![IO.Path]::IsPathRooted($stateRoot)) {
                throw 'The selected Axiom state folder is invalid. Select the edition again in Explorer workspace menu settings.'
            }
            if ($edition -eq 'Full') {
                $env:AXIOM_STATE_ROOT = $stateRoot
            }
            else {
                $env:AXIOM_MARKDOWN_STATE_ROOT = $stateRoot
            }
            Start-Process -FilePath $executable -ArgumentList @('--open-workspace', ('"' + $Folder + '"'))
        }
        catch {
            Add-Type -AssemblyName System.Windows.Forms
            [void][Windows.Forms.MessageBox]::Show($_.Exception.Message, 'Open As Axiom Workspace')
            exit 1
        }
        """;
}