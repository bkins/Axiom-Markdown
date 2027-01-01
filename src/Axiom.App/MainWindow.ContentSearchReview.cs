using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyContentSearchForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var firstPath = Path.Combine(workspace, "First.md");
        var secondPath = Path.Combine(workspace, "Second.md");
        var uniquePath = Path.Combine(workspace, "Unique.md");
        const string saved = "# First\n\nneedle and Needle\n";
        await File.WriteAllTextAsync(firstPath, saved);
        await File.WriteAllTextAsync(secondPath, "# Second\n\nneedle\n");
        await File.WriteAllTextAsync(uniquePath, "# Unique\n\nsupersession-only\n");
        await SetFolderAsync(workspace);
        await OpenAsync(firstPath);
        var first = Current!;
        first.Editor.AppendText("\nunsaved-only-token\n");
        var source = first.Session.Text;
        var document = first.Editor.Document;
        first.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F, KeyModifiers = KeyModifiers.Control | KeyModifiers.Shift });
        var initialFocus = _contentSearch.Query.IsKeyboardFocusWithin;
        await Task.Delay(100);
        await File.WriteAllTextAsync(Path.Combine(root, "shortcut-focus.txt"), $"Visible={_contentSearchHost.IsVisible}; ImmediateQueryFocus={initialFocus}; SettledQueryFocus={_contentSearch.Query.IsKeyboardFocusWithin}; Focus={FocusManager?.GetFocusedElement()?.GetType().FullName}; Binding={_shortcutBindings.GetValueOrDefault("view.contentSearch")}");
        checks["ShortcutOpensTheBackedSharedPanelAndFocusesQuery"] = _contentSearchHost.IsVisible && _contentSearch.Query.IsKeyboardFocusWithin;
        _contentSearch.Query.Text = "NEEDLE";
        _contentSearch.SearchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForContentSearchForReviewAsync();
        checks["SharedSearchButtonFindsEveryCaseInsensitiveSavedMatch"] = _contentSearchResults.Count == 3
            && _contentSearchResults.Count(result => result.FullPath == firstPath) == 2;
        _contentSearch.Query.Text = "unsaved-only-token";
        _contentSearch.Query.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Enter });
        await WaitForContentSearchForReviewAsync();
        checks["SearchReadsSavedMarkdownAndLeavesTheDraftUntouched"] = _contentSearchResults.Count == 0 && first.Session.Text == source && first.Session.IsDirty;
        _contentSearch.Query.Text = "needle";
        await _sharedCommands.ExecuteAsync("workspace.search");
        var match = _contentSearchResults.First(result => result.FullPath == firstPath);
        _contentSearch.Results.SelectedItem = match;
        _contentSearch.Results.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Enter });
        await WaitForCurrentOperationAsync();
        checks["ResultEnterSelectsTheExactMatchInTheExistingDirtyEditor"] = ReferenceEquals(Current, first) && ReferenceEquals(document, first.Editor.Document)
            && first.Editor.SelectionStart == match.MatchOffset && first.Editor.SelectedText.Equals(match.MatchedText, StringComparison.OrdinalIgnoreCase)
            && first.Editor.TextArea.IsKeyboardFocusWithin && first.Session.Text == source;
        first.Editor.Document.Replace(match.MatchOffset, match.MatchedText.Length, "changed");
        source = first.Session.Text;
        var selection = first.Editor.SelectionStart;
        await _sharedCommands.ExecuteAsync("navigation.searchResult");
        checks["ChangedWorkingMatchIsDisclosedWithoutSelectingUnrelatedText"] = first.Session.Text == source && first.Editor.SelectionStart == selection
            && _contentSearch.Status.Text!.Contains("saved match has changed", StringComparison.Ordinal);
        var missing = _contentSearchResults.Single(result => result.FullPath == secondPath);
        File.Delete(secondPath);
        _contentSearch.Results.SelectedItem = missing;
        await _sharedCommands.ExecuteAsync("navigation.searchResult");
        checks["MissingTargetKeepsTheCurrentBufferAndDoesNotRecreateFiles"] = ReferenceEquals(Current, first) && !File.Exists(secondPath)
            && _contentSearch.Status.Text!.Contains("target is unavailable", StringComparison.Ordinal);
        for (var index = 0; index < 16; index++)
        {
            await File.WriteAllTextAsync(Path.Combine(workspace, "Bulk" + index + ".md"), new string('x', 100000) + "\nneedle\n");
        }
        _contentSearch.Query.Text = "needle";
        var canceled = RunContentSearchAsync();
        var cancelEnabled = _contentSearch.CancelButton.IsEnabled;
        var footerCancelVisible = _searchOperationProgress.IsVisible && _searchOperationProgress.CancelButton.IsVisible;
        _searchOperationProgress.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await canceled;
        checks["SharedCancelStopsPublicationAndRetainsTheQuery"] = cancelEnabled && !_contentSearchRunning && _contentSearchResults.Count == 0
            && _contentSearch.Query.Text == "needle" && _contentSearch.Status.Text!.StartsWith("Search canceled", StringComparison.Ordinal);
        checks["FooterCancellationIsBackedAndHidesAfterCancellation"] = footerCancelVisible && !_searchOperationProgress.IsVisible;
        ShowOperationFailure("An operation failed");
        _status.Text = "Later information";
        checks["FooterFailureSurvivesLaterStatusMessages"] = _status.Text == "An operation failed"
            && _operationDetails.IsVisible && _dismissOperationFailure.IsVisible;
        _operationDetails.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var failureDetails = await WaitForLinkDialogForReviewAsync<ChoiceDialog>(window => window.Title == "Operation details");
        checks["FooterDetailsShowsTheRetainedFailure"] = failureDetails.GetLogicalDescendants().OfType<TextBlock>()
            .Any(text => text.Text == "An operation failed");
        ClickLinkChoiceForReview(failureDetails, "Close");
        _dismissOperationFailure.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["DismissingFailureRestoresLaterInformation"] = _status.Text == "Later information"
            && !_operationDetails.IsVisible && !_dismissOperationFailure.IsVisible;
        var older = RunContentSearchAsync();
        _contentSearch.Query.Text = "supersession-only";
        var newer = RunContentSearchAsync();
        await Task.WhenAll(older, newer);
        checks["NewerQueryOwnsThePublishedResults"] = _contentSearchResults.Count == 1 && _contentSearchResults[0].FullPath == uniquePath;
        var retained = _contentSearchResults[0];
        await ShowHelpAsync();
        checks["HelpTemporarilyReplacesSearchWithoutLosingResults"] = _helpHost.IsVisible && !_contentSearchHost.IsVisible && ReferenceEquals(retained, _contentSearchResults[0]);
        _helpPanel!.Browser.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Close Help"))
                   .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["ClosingHelpReturnsToTheRetainedSearchPanel"] = _contentSearchHost.IsVisible && !_helpHost.IsVisible
            && ReferenceEquals(retained, _contentSearchResults[0]) && _contentSearch.Query.Text == "supersession-only";
        _contentSearch.Query.Text = "needle";
        var previousFolder = RunContentSearchAsync();
        var otherFolder = Path.Combine(root, "other-workspace");
        Directory.CreateDirectory(otherFolder);
        var freshPath = Path.Combine(otherFolder, "Fresh.md");
        await File.WriteAllTextAsync(freshPath, "# Fresh\n\nfresh-root-only\n");
        await SetFolderAsync(otherFolder);
        await previousFolder;
        checks["FolderChangeCancelsOldResultsAndRetainsDirtyTabs"] = _contentSearchResults.Count == 0 && ReferenceEquals(Current, first) && first.Session.Text == source;
        _contentSearch.Query.Text = "fresh-root-only";
        await RunContentSearchAsync();
        checks["NextSearchUsesOnlyTheNewFolder"] = _contentSearchResults.Count == 1 && _contentSearchResults[0].FullPath == freshPath;
        _contentSearch.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        checks["ClosingSearchRestoresTheOutlineAndEditorFocus"] = !_contentSearchHost.IsVisible && _outlineHost.IsVisible == _preferences.ShowOutline
            && first.Editor.TextArea.IsKeyboardFocusWithin;
        checks["SearchAndNavigationPreserveSourceUndoAndSavedBytes"] = first.Session.Text == source && first.Session.IsDirty && first.Editor.CanUndo
            && ReferenceEquals(document, first.Editor.Document) && await File.ReadAllTextAsync(firstPath) == saved;
        return checks;
    }

    private async Task WaitForContentSearchForReviewAsync()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (!_contentSearchRunning) return;
            await Task.Delay(100);
        }
        throw new IOException("Content search did not finish within the native review timeout.");
    }
}
