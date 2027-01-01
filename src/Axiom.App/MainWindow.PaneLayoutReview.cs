using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPaneLayoutForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Pane layout.md");
        var saved = "# Pane layout\n\n" + string.Join('\n', Enumerable.Range(0, 80).Select(line => $"Retained Markdown line {line}"));
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var first = Current!;
        first.Editor.AppendText("\nretained unsaved source");
        first.Editor.Select(3, 4);
        first.Editor.ScrollToVerticalOffset(400);
        UpdateLayout();
        var source = first.Session.Text;
        var document = first.Editor.Document;
        var caret = first.Editor.CaretOffset;
        var selection = first.Editor.SelectionStart;
        var verticalOffset = first.Editor.TextArea.TextView.VerticalOffset;
        var presentation = _preferences;
        await _sharedCommands.ExecuteAsync("view.outline");
        _workbench.ColumnDefinitions[0].Width = new GridLength(315);
        _workbench.ColumnDefinitions[4].Width = new GridLength(305);
        WorkbenchPaneGeometry.ApplyEditorSplit(_documentGrid, true, true, 0.67);
        UpdateLayout();
        foreach (var splitter in _splitters) splitter.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyUpEvent, Key = Key.Right });
        var resized = new WorkbenchLayoutStore(_paths.Root).Load();
        checks["RoutedResizeCommitsPersistNavigatorOutlineAndEditorFraction"] = Math.Abs(resized.NavigatorWidth - 315) < 1
            && Math.Abs(resized.OutlineWidth - 305) < 1 && Math.Abs(resized.EditorFraction - 0.67) < 0.01;
        _viewMode.SelectedIndex = 2;
        checks["ReadingModeOmitsTheInactiveEditorSplitter"] = !_editorHost.IsVisible && !_splitters[2].IsVisible && _preview.IsVisible;
        _viewMode.SelectedIndex = 1;
        checks["SourceModeOmitsTheInactivePreviewSplitter"] = _editorHost.IsVisible && !_splitters[2].IsVisible && !_preview.IsVisible;
        _viewMode.SelectedIndex = 0;
        UpdateLayout();
        checks["ReturningToSplitRetainsTheChosenRatio"] = SplitFractionForPaneReview() is > 0.66 and < 0.68 && _splitters[2].IsVisible;
        _viewMode.SelectedIndex = 2;
        var secondPath = Path.Combine(root, "Other pane document.md");
        await File.WriteAllTextAsync(secondPath, "# Other\n");
        await OpenAsync(secondPath);
        UpdateLayout();
        var secondRatio = SplitFractionForPaneReview();
        _tabs.SelectedItem = first;
        var retainedReading = _viewMode.SelectedIndex == 2;
        _viewMode.SelectedIndex = 0;
        UpdateLayout();
        checks["TabModesRetainOneWorkbenchRatioAndTheirOwnDocumentModes"] = retainedReading && secondRatio is > 0.66 and < 0.68
            && SplitFractionForPaneReview() is > 0.66 and < 0.68;
        await _sharedCommands.ExecuteAsync("view.navigator");
        var hidden = !_sidebar.IsVisible && _workbench.ColumnDefinitions[0].Width.Value == 0;
        await _sharedCommands.ExecuteAsync("view.navigator");
        UpdateLayout();
        checks["NavigatorHideShowRetainsItsPreferredWidth"] = hidden && Math.Abs(_workbench.ColumnDefinitions[0].ActualWidth - 315) < 1;
        await _sharedCommands.ExecuteAsync("view.outline");
        var outlineHidden = !_outlineHost.IsVisible && _workbench.ColumnDefinitions[4].Width.Value == 0;
        await _sharedCommands.ExecuteAsync("view.outline");
        UpdateLayout();
        checks["OutlineHideShowRetainsItsPreferredWidth"] = outlineHidden && Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - 305) < 1;
        await ShowContentSearchAsync();
        _workbench.ColumnDefinitions[4].Width = new GridLength(350);
        UpdateLayout();
        _splitters[1].RaiseEvent(new KeyEventArgs { RoutedEvent = KeyUpEvent, Key = Key.Right });
        _contentSearch.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UpdateLayout();
        var outlineRestored = Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - 305) < 1;
        await ShowContentSearchAsync();
        UpdateLayout();
        checks["SearchAndOutlineKeepIndependentToolWidths"] = outlineRestored && Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - 350) < 1;
        await ShowHelpAsync();
        _helpWidth = 400;
        ApplyShellLayout();
        PersistPaneLayout();
        _helpPanel!.Browser.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Close Help"))
                   .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UpdateLayout();
        checks["HelpDoesNotOverwriteThePrimaryPaneOrNavigatorWidths"] = _contentSearchHost.IsVisible
            && Math.Abs(_workbench.ColumnDefinitions[0].ActualWidth - 315) < 1 && Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - 350) < 1
            && new WorkbenchLayoutStore(_paths.Root).Load().HelpWidth == 400;
        var originalWidth = Width;
        Width = Math.Min(originalWidth, Math.Max(MinWidth, 1000));
        await Task.Delay(100);
        var preferred = _paneLayout;
        Width = originalWidth;
        await Task.Delay(100);
        UpdateLayout();
        checks["WindowResizingClampsWithoutDiscardingPreferredDimensions"] = _paneLayout == preferred
            && Math.Abs(_workbench.ColumnDefinitions[0].ActualWidth - 315) < 1 && Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - 350) < 1;
        _viewMode.SelectedIndex = 1;
        await _sharedCommands.ExecuteAsync("view.resetLayout");
        checks["ResetRestoresPaneDefaultsWhileRetainingTheEditorMode"] = new WorkbenchLayoutStore(_paths.Root).Load() == new MarkdownWorkbenchLayout()
            && _viewMode.SelectedIndex == 1 && _preferences.ShowFileNavigator && !_preferences.ShowOutline && !_contentSearchShown && !_helpHost.IsVisible;
        checks["PaneActionsPreserveCaretSelectionDirtySourceUndoAndSavedBytes"] = ReferenceEquals(Current, first) && ReferenceEquals(document, first.Editor.Document)
            && first.Session.Text == source && first.Session.IsDirty && first.Editor.CanUndo && first.Editor.CaretOffset == caret
            && first.Editor.SelectionStart == selection && first.Editor.SelectionLength == 4
            && Math.Abs(first.Editor.TextArea.TextView.VerticalOffset - verticalOffset) < 1
            && await File.ReadAllTextAsync(path) == saved
            && _preferences.CompactWorkbench == presentation.CompactWorkbench && _preferences.ToolbarCommands == presentation.ToolbarCommands;
        _paneLayout = new MarkdownWorkbenchLayout(300, 280, 330, 380, 0.62, true);
        _helpWidth = 380;
        _contentSearchShown = true;
        _preferences = _preferences with { ShowFileNavigator = false, ShowOutline = false };
        _viewMode.SelectedIndex = 0;
        ApplyPreferences();
        ApplyView();
        PersistPaneLayout();
        var expected = new PaneLayoutReviewExpectation(new WorkbenchLayoutStore(_paths.Root).Load(), false, false, path, saved);
        await File.WriteAllTextAsync(Path.Combine(root, "expected-layout.json"), JsonSerializer.Serialize(expected));
        await FinishPaneReviewSessionAsync();
        return checks;
    }

    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPaneLayoutRestartForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var expected = JsonSerializer.Deserialize<PaneLayoutReviewExpectation>(await File.ReadAllTextAsync(Path.Combine(root, "expected-layout.json")))
            ?? throw new IOException("Pane restart expectation is missing.");
        if (!WorkspacePathBoundary.Contains(root, expected.FixturePath)) throw new IOException("Pane restart fixture must belong to its evidence directory.");
        UpdateLayout();
        checks["SeparateProcessRestoresThePersistedPaneModel"] = _paneLayout == expected.Layout && _paneLayoutLoaded;
        checks["StartupRestoresPrimaryPaneAndVisibilityPreferences"] = _contentSearchHost.IsVisible && !_sidebar.IsVisible
            && _preferences.ShowFileNavigator == expected.ShowFileNavigator && _preferences.ShowOutline == expected.ShowOutline;
        checks["StartupDoesNotReopenDocumentsOrPersistSearchContents"] = _items.Count == 1 && Current?.Session.Path is null
            && _contentSearchResults.Count == 0 && string.IsNullOrEmpty(_contentSearch.Query.Text);
        checks["FreshStartupAppliesThePersistedEditorRatio"] = SplitFractionForPaneReview() is > 0.61 and < 0.63;
        await OpenAsync(expected.FixturePath);
        await _sharedCommands.ExecuteAsync("view.navigator");
        UpdateLayout();
        checks["HiddenNavigatorRetainsItsWidthAcrossTheRealRestart"] = Math.Abs(_workbench.ColumnDefinitions[0].ActualWidth - expected.Layout.NavigatorWidth) < 1;
        await _sharedCommands.ExecuteAsync("view.outline");
        UpdateLayout();
        checks["OtherToolWidthsAndHelpPreferenceSurviveTheRealRestart"] = Math.Abs(_workbench.ColumnDefinitions[4].ActualWidth - expected.Layout.OutlineWidth) < 1
            && _paneLayout.HelpWidth == expected.Layout.HelpWidth && _paneLayout.SearchWidth == expected.Layout.SearchWidth;
        checks["RestartAndLayoutRestoreNeverSaveTheFixtureMarkdown"] = await File.ReadAllTextAsync(expected.FixturePath) == expected.SavedMarkdown
            && Current!.Session.Text == expected.SavedMarkdown && !Current.Session.IsDirty;
        await FinishPaneReviewSessionAsync();
        return checks;
    }

    private double SplitFractionForPaneReview()
    {
        var editorWidth = _documentGrid.ColumnDefinitions[0].ActualWidth;
        var previewWidth = _documentGrid.ColumnDefinitions[2].ActualWidth;
        return editorWidth > 0 && previewWidth > 0 ? editorWidth / (editorWidth + previewWidth) : double.NaN;
    }

    private async Task FinishPaneReviewSessionAsync()
    {
        _protectTimer.Stop();
        while (_protecting) await Task.Delay(20);
        foreach (var tab in Documents) await _state.DeleteDraftAsync(tab.Session.DraftKey);
        if (_sessionId is { } id) await _state.EndSessionAsync(id, true);
    }
}
