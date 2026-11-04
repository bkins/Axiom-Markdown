using System.Text.Json;

namespace Axiom.App;

internal static class ClipboardReadProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var result = await window.VerifyClipboardReadForReviewAsync();
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(Path.Combine(root, "failure.txt"), error.GetType().FullName ?? "Clipboard read failed");
        }
        finally
        {
            window.CloseForReview();
        }
    }
}
