using System.Text.Json;

namespace Axiom.App;

internal static class FileTransferReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var checks = await window.VerifyFileTransferForReviewAsync(root);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned registered Copy/Paste and Explorer actions; actual shell-selected paths with spaces/commas. User clipboard content is preserved by not executing Copy path; OS clipboard interaction, physical pointer/picker, screen reader/DPI and human acceptance remain separate."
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
