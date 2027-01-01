using System.Text.Json;

namespace Axiom.App;

internal static class FolderOutlineReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var checks = await window.VerifyFolderOutlineForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned lazy file-tree expansion, H1-H6 hierarchy, routed Enter, current/ambiguous source navigation, expansion retention, file-operation exclusion and late workspace reads. Physical pointer/keyboard, screen reader/DPI and human acceptance remain separate."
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
