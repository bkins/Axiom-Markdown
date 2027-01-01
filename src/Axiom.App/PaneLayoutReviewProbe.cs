using System.Text.Json;

namespace Axiom.App;

internal static class PaneLayoutReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root, bool restart)
    {
        Directory.CreateDirectory(root);
        var phase = restart ? "phase-two" : "phase-one";
        try
        {
            var checks = restart ? await window.VerifyPaneLayoutRestartForReviewAsync(root) : await window.VerifyPaneLayoutForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, phase + ".json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned pane geometry and routed resize commits with isolated layout/preferences; phase two is a separate process using production startup restoration. Physical dragging/DPI and human acceptance remain separate."
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(Path.Combine(root, phase + "-failure.txt"), error.ToString());
        }
        finally
        {
            window.CloseForReview();
        }
    }
}
