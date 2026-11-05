using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFindReplaceForReviewAsync()
    {
        var checks = new Dictionary<string, bool>();
        var tab = Current!;
        var original = tab.Editor.Text;
        const string source = "alpha beta alpha";
        tab.Editor.Text = source;
        tab.Editor.Select(0, 0);
        var operation = _sharedCommands.ExecuteAsync("editor.find");
        var window = await WaitForLinkDialogForReviewAsync<WorkbenchFindReplaceWindow>();
        window.FindField.Text = "missing";
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["FindReportsNoMatchWithoutEditing"] = window.Status.Text == "No match." && tab.Editor.Text == source;
        window.FindField.Text = "alpha";
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["FindSelectsAndWraps"] = tab.Editor.SelectionStart == 0 && window.Status.Text!.Contains("wrapped", StringComparison.Ordinal);
        window.ReplaceField.Text = "omega";
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var replaced = tab.Editor.Text == "omega beta omega";
        window.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        tab.Editor.Undo();
        checks["ReplaceAllHasOneUndo"] = replaced && tab.Editor.Text == source;
        operation = _sharedCommands.ExecuteAsync("editor.find");
        window = await WaitForLinkDialogForReviewAsync<WorkbenchFindReplaceWindow>();
        window.FindField.Text = "alpha";
        window.ReplaceField.Text = "changed";
        tab.Editor.Document.Insert(tab.Editor.Document.TextLength, " later");
        var changed = tab.Editor.Text;
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["StaleFindCannotEditChangedDocument"] = tab.Editor.Text == changed && window.Status.Text!.Contains("changed", StringComparison.Ordinal);
        window.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        tab.Editor.Undo();
        operation = _sharedCommands.ExecuteAsync("editor.find");
        window = await WaitForLinkDialogForReviewAsync<WorkbenchFindReplaceWindow>();
        window.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["CloseFindWithoutEditingRetainsSource"] = tab.Editor.Text == source;
        tab.Editor.TextArea.Focus();
        var shortcut = new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.H, KeyModifiers = KeyModifiers.Control };
        tab.Editor.RaiseEvent(shortcut);
        window = await WaitForLinkDialogForReviewAsync<WorkbenchFindReplaceWindow>();
        checks["ControlHOpensFindForTheEditor"] = shortcut.Handled && window.IsVisible;
        window.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(50);
        tab.Editor.Text = original;
        return checks;
    }
}
