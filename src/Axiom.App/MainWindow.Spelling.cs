using AvaloniaEdit.Rendering;
using Avalonia.Controls;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly EnglishSpellingService _spelling = new();

    private async void ScheduleSpelling(EditorTab tab)
    {
        tab.SpellingCancellation?.Cancel();
        tab.SpellingCancellation?.Dispose();
        var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        tab.SpellingCancellation = cancellation;
        tab.SpellingIssues = [];
        tab.SpellingUnderline.Ranges = [];
        tab.Editor.TextArea.TextView.InvalidateLayer(KnownLayer.Selection);
        if (!_preferences.SpellCheck || _closing || !_items.Contains(tab)) return;
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var version = document.Version;
        var ignored = _preferences.PersonalWords.Concat(tab.IgnoredSpelling).ToArray();
        try
        {
            await Task.Delay(450, token);
            var issues = await Task.Run(() => _spelling.FindIssues(source, ignored, token), token);
            if (token.IsCancellationRequested || _closing || !_items.Contains(tab) || !_preferences.SpellCheck
                || !ReferenceEquals(tab.Editor.Document, document) || !ReferenceEquals(document.Version, version)) return;
            tab.SpellingIssues = issues;
            tab.SpellingUnderline.Ranges = issues.Select(issue => new WorkbenchTextRange(issue.Offset, issue.Length)).ToArray();
            tab.Editor.TextArea.TextView.InvalidateLayer(KnownLayer.Selection);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            if (!_closing) _status.Text = "Spelling check unavailable: " + error.Message;
        }
    }

    private void AddSpellingMenu(ContextMenu menu, EditorTab tab)
    {
        if (!_preferences.SpellCheck || !ReferenceEquals(Current, tab)) return;
        var issue = tab.SpellingIssues.FirstOrDefault(item => tab.Editor.CaretOffset >= item.Offset && tab.Editor.CaretOffset <= item.Offset + item.Length);
        if (issue is null) return;
        var document = tab.Editor.Document;
        var version = document.Version;
        var draftKey = tab.Session.DraftKey;
        bool IsCurrent()
        {
            return !_closing && !_busy && _preferences.SpellCheck && _items.Contains(tab) && ReferenceEquals(Current, tab)
                && tab.Session.DraftKey == draftKey && ReferenceEquals(tab.Editor.Document, document) && ReferenceEquals(document.Version, version);
        }
        menu.Items.Add(WorkbenchSpellingMenu.Create(issue.Word, _spelling.Suggest(issue.Word)
          , suggestion =>
        {
            if (!IsCurrent()) return;
            document.Replace(issue.Offset, issue.Length, suggestion);
            tab.Editor.TextArea.Focus();
        }
          , () =>
        {
            if (!IsCurrent()) return;
            tab.IgnoredSpelling.Add(issue.Word);
            ScheduleSpelling(tab);
        }
          , () =>
        {
            if (!IsCurrent()) return;
            try
            {
                var words = string.Join('\n', _preferences.PersonalWords.Append(issue.Word).Distinct(StringComparer.OrdinalIgnoreCase));
                var updated = _preferences with { PersonalDictionary = words };
                EditorPreferencesStore.ValidateDictionary(updated);
                new EditorPreferencesStore(_paths.Root).Save(updated);
                _preferences = updated;
                ApplyPreferences(save: false);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _status.Text = "Could not save personal dictionary: " + error.Message;
            }
        }
          , _preferences.PersonalWords.Length < 1000));
    }
}
