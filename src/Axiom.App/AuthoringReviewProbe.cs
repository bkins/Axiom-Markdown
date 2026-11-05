using System.Text.Json;

namespace Axiom.App;

internal static class AuthoringReviewProbe
{
    internal static async Task RunAsync(MainWindow window, string root)
    {
        Directory.CreateDirectory(root);
        try
        {
            var checks = new Dictionary<string, bool>(window.VerifyAuthoringInputForReview())
                         {
                             ["CodeColorTimerWorksWithoutPreview"] = await window.VerifyCodeColorTimerWithoutPreviewAsync()
                         };
            foreach (var check in await window.VerifySpellingForReviewAsync()) checks.Add(check.Key, check.Value);
            foreach (var check in await window.VerifyUpdateSettingsForReviewAsync()) checks.Add(check.Key, check.Value);
            foreach (var check in await window.VerifyFindReplaceForReviewAsync()) checks.Add(check.Key, check.Value);
            foreach (var check in await window.VerifyDocumentImportForReviewAsync(root)) checks.Add(check.Key, check.Value);
            await File.WriteAllTextAsync(Path.Combine(root, "result.json"), JsonSerializer.Serialize(new
            {
                Checks = checks
              , Passed = checks.Values.All(value => value)
              , Scope  = "Owned native TextArea routed keys and grouped Undo; physical typing and human acceptance remain separate."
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
