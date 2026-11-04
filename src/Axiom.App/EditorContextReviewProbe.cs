using System.Text.Json;

namespace Axiom.App;

internal static class EditorContextReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var checks = await window.VerifyEditorContextForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned editor context routing, formatting and image insertion, cancellation, tab guards, bitmap fixture, Save As and saved-file invariants. The system clipboard is unchanged; physical pointer/clipboard, screen reader/DPI and human acceptance remain separate."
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
