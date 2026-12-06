using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPreviewSettingsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Preview settings.md");
        const string saved = "first\nsecond\n\n# Heading\n\nlast\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nunsaved buffer");
        tab.Editor.Select(2, 3);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var undo = tab.Editor.CanUndo;
        await ApplyPreviewChoicesForReviewAsync(true, true, true);
        checks["EnabledAnnotationsAndLineBreaksReachNativePreview"] = await PreviewConditionForReviewAsync(tab,
            "document.querySelectorAll('a.source-navigation').length > 0 && document.querySelector('a.source-navigation').textContent.includes('Line 1') && document.querySelector('p').querySelectorAll('br').length > 0");
        var export = new DocumentExportService();
        var shown = await export.WriteAsync(CaptureExportSnapshot(tab), Path.Combine(root, "breaks-enabled.html"), false, [path], _paths.Root);
        checks["EnabledLineBreaksReachCurrentBufferExport"] = (await File.ReadAllTextAsync(shown.Path)).Contains("<br", StringComparison.Ordinal);
        await ApplyPreviewChoicesForReviewAsync(false, true, false);
        checks["HiddenAnnotationsAndSoftBreaksReachNativePreview"] = await PreviewConditionForReviewAsync(tab,
            "document.querySelectorAll('a.source-navigation').length === 0 && document.querySelector('p').querySelectorAll('br').length === 0");
        var loaded = new EditorPreferencesStore(_paths.Root).Load();
        checks["ChoicesPersistIncludingHiddenLineLabelPreference"] = !loaded.ShowPreviewNavigation && loaded.ShowPreviewLineNumbers && !loaded.PreserveLineBreaks;
        var snapshot = CaptureExportSnapshot(tab);
        var hidden = await export.WriteAsync(snapshot, Path.Combine(root, "breaks-disabled.html"), false, [path], _paths.Root);
        var html = await File.ReadAllTextAsync(hidden.Path);
        checks["DisabledLineBreaksReachExportWithoutLosingUnsavedText"] = !snapshot.PreserveLineBreaks && snapshot.Markdown == source
            && !html.Contains("<br", StringComparison.Ordinal) && html.Contains("unsaved buffer", StringComparison.Ordinal);
        var applied = _preferences;
        var operation = ShowEditorSettingsAsync();
        var dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        ClickPreviewSettingsForReview(dialog, "Reset editor defaults");
        checks["ResetStagesPreviewDefaultsWithoutChangingPreferences"] = dialog.PreviewFields!.Read() == new WorkbenchPreviewValues(true, false, true)
            && _preferences == applied;
        ClickPreviewSettingsForReview(dialog, "Cancel");
        await operation;
        checks["ResetCancelRetainsPersistedPreviewChoices"] = _preferences == applied && new EditorPreferencesStore(_paths.Root).Load() == applied;
        checks["PreviewSettingsAndExportsRetainEditorAndSavedSource"] = ReferenceEquals(document, tab.Editor.Document) && ReferenceEquals(Current, tab)
            && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CaretOffset == caret
            && tab.Editor.SelectionLength == 3 && tab.Editor.CanUndo == undo && await File.ReadAllTextAsync(path) == saved;
        checks["SuccessfulCurrentPreviewHasNoFailureNotice"] = _notice.Text?.StartsWith("Preview could not be rendered", StringComparison.Ordinal) != true;
        tab.Editor.AppendText("\n\n```mermaid\ngraph LR\n  Draft --> Preview\n```\n");
        foreach (var appearance in new[] { AppearancePreference.Dark, AppearancePreference.Light, AppearancePreference.Dark })
        {
            _preferences = _preferences with { Appearance = appearance };
            ApplyPreferences(save: false);
            var theme = JsonSerializer.Serialize(appearance.ToString().ToLowerInvariant());
            var currentThemeRendered = await PreviewConditionForReviewAsync(tab,
                $"document.documentElement.dataset.theme === {theme} && document.querySelector('h1')?.textContent === 'Heading' && !!document.querySelector('.mermaid-diagram svg')");
            var noError = _notice.Text?.StartsWith("Preview could not be rendered", StringComparison.Ordinal) != true;
            var key = $"ThemeTransition{checks.Count}{appearance}RendersCurrentPreviewWithoutFailure";
            checks[key] = currentThemeRendered && noError;
        }

        var app = Avalonia.Application.Current!;
        var originalTheme = app.RequestedThemeVariant;
        try
        {
            app.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
            _preferences = _preferences with { Appearance = AppearancePreference.Dark };
            ApplyPreferences(save: false);
            const string diagramPalette = "getComputedStyle(document.querySelector('.mermaid-diagram svg .node rect')).fill";
            var explicitDarkRendered = await PreviewConditionForReviewAsync(tab, "!!document.querySelector('.mermaid-diagram svg .node rect')");
            var darkFill = explicitDarkRendered ? ReviewProbe.DecodeScriptResult(await _preview.InvokeScript(diagramPalette)) : null;

            _preferences = _preferences with { Appearance = AppearancePreference.System };
            ApplyPreferences(save: false);
            var systemDarkRendered = await PreviewConditionForReviewAsync(tab, "!!document.querySelector('.mermaid-diagram svg .node rect')");
            var systemFill = systemDarkRendered ? ReviewProbe.DecodeScriptResult(await _preview.InvokeScript(diagramPalette)) : null;
            checks["SystemDarkMermaidUsesExplicitDarkPalette"] = !string.IsNullOrEmpty(darkFill) && systemFill == darkFill;
        }
        finally
        {
            app.RequestedThemeVariant = originalTheme;
        }

        return checks;
    }

    private async Task ApplyPreviewChoicesForReviewAsync(bool navigation, bool lineNumbers, bool lineBreaks)
    {
        var operation = ShowEditorSettingsAsync();
        var dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        dialog.PreviewFields!.Navigation.IsChecked = navigation;
        dialog.PreviewFields.LineNumbers.IsChecked = lineNumbers;
        dialog.PreviewFields.LineBreaks.IsChecked = lineBreaks;
        dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
    }

    private async Task<bool> PreviewConditionForReviewAsync(EditorTab tab, string condition)
    {
        for (var attempt = 0; attempt < 60; attempt++)
        {
            try
            {
                var script = $"document.documentElement.dataset.linkToken === {JsonSerializer.Serialize(tab.Token)} && ({condition})";
                if (ReviewProbe.DecodeScriptResult(await _preview.InvokeScript(script)) == "true") return true;
            }
            catch (Exception)
            {
            }
            await Task.Delay(100);
        }
        return false;
    }

    private static void ClickPreviewSettingsForReview(Window window, string label)
    {
        window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
