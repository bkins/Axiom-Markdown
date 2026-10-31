using System.Text.Json;

namespace Axiom.App;

internal static class ShortcutReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var sample = Path.Combine(root, "Shortcuts.md");
            await File.WriteAllTextAsync(sample, "# Shortcuts\n\nsaved source\n");
            await window.OpenAsync(sample);
            var checks = await window.VerifyShortcutsForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned native shortcut/palette windows, isolated state and fixture; physical input and human acceptance remain separate."
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(Path.Combine(root, "failure.txt"), error.ToString());
        }
        finally
        {
            window.CloseForReview();
        }
    }
}
