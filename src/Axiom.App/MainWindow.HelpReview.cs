using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyHelpForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Help fixture.md");
        const string saved = "# Retained\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("unsaved source");
        tab.Editor.Select(2, 3);
        var source = tab.Session.Text;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionLength;
        var undo = tab.Editor.CanUndo;
        var outline = _outlineHost.IsVisible;
        tab.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F1 });
        await Task.Delay(150);
        checks["F1OpensNonmodalEmbeddedEditionHelp"] = _helpHost.IsVisible && _helpPanel is not null && IsEnabled
            && _helpPanel.Browser.Topics.ItemCount > 0 && _helpPanel.Browser.SelectedTopic?.Label == "Documents";
        var help = _helpPanel!;
        var ready = false;
        for (var attempt = 0; attempt < 60 && !ready; attempt++)
        {
            try
            {
                ready = ReviewProbe.DecodeScriptResult(await help.PreviewForReview.InvokeScript("document.body.textContent.includes('Axiom Markdown User Guide')")) == "true";
            }
            catch (Exception)
            {
            }
            if (!ready) await Task.Delay(100);
        }
        checks["BundledGuideRendersOffline"] = ready;
        help.Browser.Search.Focus();
        help.Browser.Search.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Text = "unsaved" });
        await Task.Delay(150);
        checks["RoutedHelpTypingFindsBodyPassages"] = help.Browser.Search.Text == "unsaved" && help.Browser.Results.ItemCount > 0
            && help.Browser.Search.IsKeyboardFocusWithin;
        help.Browser.Results.SelectedIndex = 0;
        await Task.Delay(150);
        var marked = ReviewProbe.DecodeScriptResult(await help.PreviewForReview.InvokeScript("!!document.querySelector('mark')"));
        await File.WriteAllTextAsync(Path.Combine(root, "passage-diagnostic.json"), System.Text.Json.JsonSerializer.Serialize(new
        {
            Topic = help.Browser.SelectedTopic
          , Match = help.Browser.Results.SelectedItem
          , Status = help.Browser.Status.Text
          , Dom = await help.PreviewForReview.InvokeScript("JSON.stringify({headings:[...document.querySelectorAll('h1,h2,h3')].slice(0,8).map(node=>({id:node.id,text:node.textContent})),marks:document.querySelectorAll('mark').length})")
        }));
        checks["PassageSelectionNavigatesAndHighlights"] = marked == "true";
        checks["HelpNavigationRetainsDirtySelectionAndUndo"] = ReferenceEquals(Current, tab) && tab.Session.Text == source
            && tab.Editor.CaretOffset == caret && tab.Editor.SelectionLength == selection && tab.Editor.CanUndo == undo;
        tab.Editor.TextArea.Focus();
        tab.Editor.Select(tab.Editor.Document.TextLength, 0);
        tab.Editor.TextArea.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Text = " typing while Help stays open" });
        await Task.Delay(700);
        checks["EditorTypingWorksWithEmbeddedHelpAndRetainsFocus"] = tab.Session.Text == source + " typing while Help stays open"
            && tab.Editor.TextArea.IsKeyboardFocusWithin && _helpHost.IsVisible;
        tab.Editor.Undo();
        checks["TypingWithHelpSupportsUndoAndDoesNotSave"] = tab.Session.Text == source && await File.ReadAllTextAsync(path) == saved;
        help.Browser.Search.Text = "no-matching-help-passage-91827";
        await Task.Delay(100);
        checks["NoMatchesHaveVisibleFeedback"] = help.Browser.Results.ItemCount == 0 && help.Browser.Status.Text == "No matching Help text.";
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)ClientSize.Width, (int)ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(this);
            bitmap.Save(Path.Combine(root, "embedded-help.png"), PngBitmapEncoderOptions.Default);
        }
        help.Browser.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Close Help"))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["ClosingHelpRestoresPriorPaneAndEditor"] = !_helpHost.IsVisible && _outlineHost.IsVisible == outline
            && tab.Session.Text == source && tab.Editor.TextArea.IsKeyboardFocusWithin;
        var recentOperation = _sharedCommands.ExecuteAsync("document.recent");
        await Task.Delay(100);
        var recent = OwnedWindows.Single(window => window.Title == "Recent documents");
        recent.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Help"))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(100);
        var contextHelp = recent.OwnedWindows.Single(window => window.Title == "Axiom Markdown Help");
        var contextualPanel = (MarkdownHelpPanel)contextHelp.Content!;
        checks["ModalContextHelpIsOwnedByTheDialogAndSelectsItsTopic"] = contextHelp.IsEnabled
            && contextualPanel.Browser.SelectedTopic?.Label.Contains("Recent documents", StringComparison.Ordinal) == true;
        contextHelp.Close();
        recent.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await recentOperation;
        checks["ContextHelpCancelRetainsDirtySourceAndHistory"] = tab.Session.Text == source && tab.Session.IsDirty
            && RecentDocuments.Load().Any(entry => entry.Path == path) && await File.ReadAllTextAsync(path) == saved;
        return checks;
    }
}
