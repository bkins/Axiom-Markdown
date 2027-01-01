using System.Text.Json;

namespace Axiom.App;

internal static class TabReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var sample = Path.Combine(root, "Original.md");
            await File.WriteAllTextAsync(sample, "# Original\n\nretained source\n");
            await window.OpenAsync(sample);
            var checks = await window.VerifyTabsForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned native window and isolated fixture; physical pointer/drag and human acceptance remain separate."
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
