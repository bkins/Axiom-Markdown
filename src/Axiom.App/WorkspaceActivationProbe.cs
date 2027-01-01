using System.Diagnostics;
using System.Text.Json;

namespace Axiom.App;

internal static class WorkspaceActivationProbe
{
    internal static string? Root { get; private set; }

    internal static void Configure(string root, string stateVariable)
    {
        Root = Path.GetFullPath(root);
        if (Directory.Exists(Root)) throw new IOException("Choose a fresh activation evidence directory.");
        Directory.CreateDirectory(Root);
        Environment.SetEnvironmentVariable(stateVariable, Path.Combine(Root, "state"));
    }

    internal static async Task ForwardAsync(string folder)
    {
        using var sender = Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = false
          , ArgumentList = { "--open-workspace", folder }
        }) ?? throw new IOException("Could not launch the workspace sender.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await sender.WaitForExitAsync(timeout.Token);
        Require(sender.ExitCode == 0, "Workspace sender did not receive an acknowledgement.");
    }

    internal static async Task WaitForAsync(Func<bool> match, string message)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (match()) return;
            await Task.Delay(50);
        }

        throw new IOException(message);
    }

    internal static void Require(bool success, string message)
    {
        if (!success) throw new IOException(message);
    }

    internal static Task WriteResultAsync(object result) =>
        File.WriteAllTextAsync(Path.Combine(Root!, "result.json"), JsonSerializer.Serialize(result));

    internal static Task WriteFailureAsync(Exception failure) =>
        File.WriteAllTextAsync(Path.Combine(Root!, "failure.txt"), failure.ToString());
}