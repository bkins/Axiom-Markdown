using System.Text.Json;

namespace Axiom.App;

internal static class PaletteReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var sample = Path.Combine(root, "Palette.md");
            await File.WriteAllTextAsync(sample, "# Palette\n\nsample source\n");
            await window.OpenAsync(sample);
            var checks = await window.VerifyPaletteForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned native palette window with isolated state; no preference writes or physical-pointer acceptance."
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
