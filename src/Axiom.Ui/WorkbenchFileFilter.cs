using Avalonia.Controls;
using Avalonia.Input;

namespace Axiom.Ui;

public sealed class WorkbenchFileFilter(TextBox   query
                                      , Control   panel
                                      , TextBlock status
                                      , Action    focusNavigator)
{
    public void Show()
    {
        panel.IsVisible = true;
        query.Focus();
    }

    public void Toggle()
    {
        if (panel.IsVisible) Hide();
        else Show();
    }

    public void Hide()
    {
        var wasFocused = panel.IsKeyboardFocusWithin;
        panel.IsVisible = false;
        if (wasFocused) focusNavigator();
    }

    public void Clear() => query.Text = "";

    public void HandleKeyDown(KeyEventArgs eventArgs)
    {
        if (eventArgs.Key != Key.Escape) return;
        Hide();
        eventArgs.Handled = true;
    }

    public void UpdateStatus(int matchingDocuments)
    {
        var filter = query.Text?.Trim() ?? "";
        status.IsVisible = filter.Length > 0;
        status.Text = filter.Length == 0 ? "" : $"Filter: {filter} — {matchingDocuments} matching document{(matchingDocuments == 1 ? "" : "s")}. Open the filter to clear it.";
    }

    public void ShowHiddenDocument(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(query.Text)) return;
        status.IsVisible = true;
        status.Text = $"Active document hidden by filter: {relativePath}. Open the filter to clear it; Escape hides without clearing.";
    }
}
