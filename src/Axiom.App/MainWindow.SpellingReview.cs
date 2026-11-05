using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifySpellingForReviewAsync()
    {
        var checks = new Dictionary<string, bool>();
        _preferences = _preferences with { SpellCheck = true, PersonalDictionary = "Axiom" };
        var first = Current!;
        const string source = "speling Axiom https://urltypooo.example\n\n```cs\nfencedtypooo\n```";
        first.Editor.Text = source;
        await WaitForSpellingAsync(first, 1);
        checks["SpellingChecksProseAndSkipsCodeUrlsAndPersonalWords"] = first.SpellingIssues.Single().Word == "speling";
        var second = AddTab(_documents.NewDocument());
        second.Editor.Text = "ordinary correct words";
        await Task.Delay(900);
        checks["SpellingResultsAreIsolatedByTab"] = second.SpellingIssues.Count == 0 && first.SpellingIssues.Count == 1;
        second.Editor.Text = "outdatedtypooo";
        await Task.Delay(100);
        second.Editor.Text = "replacementtypooo";
        await WaitForSpellingAsync(second, 1);
        checks["PendingSpellingUsesOnlyTheLatestDocumentVersion"] = second.SpellingIssues.Single().Word == "replacementtypooo"
            && first.SpellingIssues.Single().Word == "speling";
        _tabs.SelectedItem = first;
        first.Editor.Select(2, 0);
        var menu = BuildEditorContextMenu(first.Editor);
        var spelling = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Spelling: speling"));
        var suggestion = spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "spelling"));
        suggestion.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        checks["SpellingSuggestionReplacesOnlyTheWord"] = first.Editor.Text.StartsWith("spelling Axiom", StringComparison.Ordinal);
        first.Editor.Undo();
        await WaitForSpellingAsync(first, 1);
        first.Editor.Select(2, 0);
        menu = BuildEditorContextMenu(first.Editor);
        spelling = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Spelling: speling"));
        suggestion = spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "spelling"));
        first.Editor.AppendText(" change");
        var changed = first.Editor.Text;
        suggestion.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        checks["StaleSpellingSuggestionCannotChangeNewText"] = first.Editor.Text == changed;
        first.Editor.Undo();
        await WaitForSpellingAsync(first, 1);
        first.Editor.Select(2, 0);
        menu = BuildEditorContextMenu(first.Editor);
        spelling = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Spelling: speling"));
        spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Ignore")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(900);
        checks["IgnoreSuppressesTheWordWithoutEditingSource"] = first.SpellingIssues.Count == 0 && first.Editor.Text == source;
        first.IgnoredSpelling.Clear();
        ScheduleSpelling(first);
        await WaitForSpellingAsync(first, 1);
        first.Editor.Select(2, 0);
        menu = BuildEditorContextMenu(first.Editor);
        spelling = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Spelling: speling"));
        spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add to dictionary")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(900);
        var persisted = new EditorPreferencesStore(_paths.Root).Load();
        checks["PersonalDictionaryPersistsAndSuppressesTheWord"] = persisted.PersonalWords.Contains("speling", StringComparer.OrdinalIgnoreCase)
            && first.SpellingIssues.Count == 0 && first.Editor.Text == source;
        _preferences = _preferences with { SpellCheck = false };
        ScheduleSpelling(first);
        checks["DisablingSpellingClearsUnderlines"] = first.SpellingIssues.Count == 0 && first.SpellingUnderline.Ranges.Count == 0;
        var settingsOperation = ShowEditorSettingsAsync();
        var settings = await WaitForLinkDialogForReviewAsync<WorkbenchSettingsWindow>();
        var fields = settings.GetLogicalDescendants().OfType<WorkbenchSpellingFields>().Single();
        fields.PersonalWordsField.Text = "discardedword";
        ClickLinkChoiceForReview(settings, "Cancel");
        await settingsOperation;
        persisted = new EditorPreferencesStore(_paths.Root).Load();
        checks["CancelSpellingSettingsPreservesTheDictionary"] = persisted.PersonalWords.Contains("speling", StringComparer.OrdinalIgnoreCase)
            && !persisted.PersonalWords.Contains("discardedword", StringComparer.OrdinalIgnoreCase);
        settingsOperation = ShowEditorSettingsAsync();
        settings = await WaitForLinkDialogForReviewAsync<WorkbenchSettingsWindow>();
        fields = settings.GetLogicalDescendants().OfType<WorkbenchSpellingFields>().Single();
        fields.PersonalWordsField.Text = "invalid 123";
        settings.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["InvalidPersonalDictionaryKeepsSettingsOpen"] = settings.IsVisible && _preferences.PersonalWords.Contains("speling", StringComparer.OrdinalIgnoreCase);
        fields.PersonalWordsField.Text = "Axiom\ncustomword";
        fields.EnabledField.IsChecked = true;
        settings.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await settingsOperation;
        persisted = new EditorPreferencesStore(_paths.Root).Load();
        checks["SpellingSettingsApplyAndPersist"] = persisted.SpellCheck && persisted.PersonalWords.SequenceEqual(new[] { "Axiom", "customword" });
        return checks;
    }

    private static async Task WaitForSpellingAsync(EditorTab tab, int count)
    {
        for (var attempt = 0; attempt < 80; attempt++)
        {
            if (tab.SpellingIssues.Count == count) return;
            await Task.Delay(50);
        }
        throw new IOException("Spelling results did not arrive in the owned review tab.");
    }
}
