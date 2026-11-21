using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchTextSearchPanel _contentSearch = new();
    private readonly Border _contentSearchHost = new()
    {
        IsVisible       = false
      , Padding         = new Thickness(8)
      , BorderThickness = new Thickness(1, 0, 0, 0)
    };
    private readonly ObservableCollection<WorkspaceSearchResult> _contentSearchResults = [];
    private CancellationTokenSource? _contentSearchCancellation;
    private int _contentSearchGeneration;
    private bool _contentSearchRunning;
    private bool _contentSearchShown;

    private void BuildContentSearchPanel()
    {
        _contentSearch.ConfigureResults<WorkspaceSearchResult>(result => new WorkbenchTextSearchRow(result.RelativePath, result.Excerpt, result.LineNumber));
        _contentSearch.Results.ItemsSource = _contentSearchResults;
        _contentSearchHost.Child = _contentSearch;
        _sharedCommands.Register(new WorkbenchCommand("workspace.search", "Run saved Markdown search", RunContentSearchAsync
                                                     , () => GetMenuAvailability("workspace.search", null)));
        _sharedCommands.Register(new WorkbenchCommand("workspace.cancelSearch", "Cancel saved Markdown search", CancelContentSearchAsync
                                                     , () => GetMenuAvailability("workspace.cancelSearch", null)));
        _sharedCommands.Register(new WorkbenchCommand("navigation.searchResult", "Open selected content match", () => RunAsync(OpenContentSearchResultAsync)
                                                     , () => GetMenuAvailability("navigation.searchResult", null)));
        _sharedPresenter.Bind(_contentSearch.SearchButton, "workspace.search");
        _sharedPresenter.Bind(_contentSearch.CancelButton, "workspace.cancelSearch");
        _sharedPresenter.Bind(_contentSearch.OpenButton, "navigation.searchResult");
        _contentSearch.CancelButton.IsVisible = true;
        _contentSearch.CloseButton.IsVisible = true;
        _contentSearch.CloseButton.Click += (_, _) =>
        {
            _contentSearchShown = false;
            ApplyShellLayout();
            PersistPaneLayout();
            Current?.Editor.TextArea.Focus();
        };
        _contentSearch.Results.SelectionChanged += (_, _) => RefreshFeatureMenus();
        Closed += (_, _) =>
        {
            _contentSearchCancellation?.Cancel();
            _contentSearchCancellation?.Dispose();
        };
    }

    private async Task ShowContentSearchAsync()
    {
        ExitFocusedView();
        _contentSearchShown = true;
        _helpHost.IsVisible = false;
        ApplyShellLayout();
        PersistPaneLayout();
        _contentSearchHost.UpdateLayout();
        await Dispatcher.UIThread.InvokeAsync(() => _contentSearch.Query.Focus(), DispatcherPriority.Loaded);
    }

    private async Task RunContentSearchAsync()
    {
        var root = _folder;
        var query = _contentSearch.Query.Text ?? "";
        InvalidateContentSearch();
        if (root is null || string.IsNullOrWhiteSpace(query))
        {
            _contentSearch.Status.Text = root is null ? "Open a workspace before searching saved Markdown." : "Enter text to search saved Markdown.";
            return;
        }
        _contentSearchCancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        var token = _contentSearchCancellation.Token;
        var generation = _contentSearchGeneration;
        _contentSearchRunning = true;
        _contentSearch.Status.Text = "Searching saved Markdown…";
        _searchOperationProgress.Show("Searching saved Markdown…", null, true);
        RefreshFeatureMenus();
        try
        {
            var response = await Task.Run(() => new WorkspaceSearchService(_files).SearchAsync(root, query, token), token);
            if (generation != _contentSearchGeneration || root != _folder) return;
            foreach (var result in response.Results) _contentSearchResults.Add(result);
            var matches = response.Results.Count == 1 ? "1 match in saved Markdown." : $"{response.Results.Count} matches in saved Markdown.";
            var skipped = response.SkippedPaths.Count == 0 ? "" : $" Skipped {response.SkippedPaths.Count} unreadable paths.";
            _contentSearch.Status.Text = matches + skipped;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The cancel, newer query or folder change owns the visible state.
        }
        catch (Exception error)
        {
            if (generation == _contentSearchGeneration) _contentSearch.Status.Text = "Content search failed: " + error.Message;
        }
        finally
        {
            if (generation == _contentSearchGeneration)
            {
                _contentSearchRunning = false;
                _searchOperationProgress.Hide();
            }
            RefreshFeatureMenus();
        }
    }

    private Task CancelContentSearchAsync()
    {
        InvalidateContentSearch();
        _contentSearch.Status.Text = "Search canceled; query retained.";
        RefreshFeatureMenus();
        return Task.CompletedTask;
    }

    private void InvalidateContentSearch()
    {
        _contentSearchCancellation?.Cancel();
        _contentSearchCancellation?.Dispose();
        _contentSearchCancellation = null;
        _contentSearchGeneration++;
        _contentSearchRunning = false;
        _searchOperationProgress.Hide();
        _contentSearchResults.Clear();
    }

    private async Task OpenContentSearchResultAsync()
    {
        if (_folder is not { } root || _contentSearch.Results.SelectedItem is not WorkspaceSearchResult result) return;
        var reader = new MarkdownLinkTargetReader(_files);
        var target = await reader.ReadAsync(root, result.FullPath, _lifetime.Token);
        if (root != _folder) return;
        if (target.Status != MarkdownLinkResolutionStatus.Resolved)
        {
            _contentSearch.Status.Text = "Search target is unavailable; run search again.";
            return;
        }
        await OpenAsync(result.FullPath);
        if (root != _folder || Current is not { } tab || !SamePath(tab.Session.Path, result.FullPath)) return;
        if (result.MatchOffset < 0 || result.MatchOffset + result.MatchedText.Length > tab.Session.Text.Length
            || !tab.Session.Text.AsSpan(result.MatchOffset, result.MatchedText.Length).Equals(result.MatchedText, StringComparison.OrdinalIgnoreCase))
        {
            _contentSearch.Status.Text = "Opened the document, but the saved match has changed in its working buffer.";
            return;
        }
        tab.Editor.Select(result.MatchOffset, result.MatchedText.Length);
        tab.Editor.ScrollToLine(tab.Editor.Document.GetLineByOffset(result.MatchOffset).LineNumber);
        tab.Editor.TextArea.Focus();
        _contentSearch.Status.Text = "Opened saved-text match at line " + result.LineNumber + "; working buffer retained.";
    }
}
