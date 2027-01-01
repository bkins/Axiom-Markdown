using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit;

namespace Axiom.Ui;

public sealed class WorkbenchFindReplaceWindow : Window
{
    private readonly TextEditor _editor;
    private readonly Func<bool> _isCurrent;
    private readonly Func<string, string, bool> _canReplace;
    private readonly AvaloniaEdit.Document.TextDocument _document;
    private AvaloniaEdit.Document.ITextSourceVersion _version;

    public TextBox FindField { get; } = new() { PlaceholderText = "Find text" };
    public TextBox ReplaceField { get; } = new() { PlaceholderText = "Replace with" };
    public Button NextButton { get; } = new() { Content = "Find next" };
    public Button ReplaceButton { get; } = new() { Content = "Replace" };
    public Button ReplaceAllButton { get; } = new() { Content = "Replace all" };
    public Button CloseButton { get; } = new() { Content = "Close", IsCancel = true };
    public TextBlock Status { get; } = new() { TextWrapping = TextWrapping.Wrap };

    public WorkbenchFindReplaceWindow(TextEditor                  editor
                                    , Func<bool>                  isCurrent
                                    , Func<string, string, bool>? canReplace = null)
    {
        _editor = editor;
        _isCurrent = isCurrent;
        _canReplace = canReplace ?? ((_, _) => true);
        _document = editor.Document;
        _version = _document.Version;
        Title = "Find and replace";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        NextButton.Click += (_, _) => FindNext();
        ReplaceButton.Click += (_, _) => ReplaceOne();
        ReplaceAllButton.Click += (_, _) => ReplaceAll();
        CloseButton.Click += (_, _) => Close();
        Content = new StackPanel
                  {
                      Margin = new Thickness(15)
                    , Spacing = 10
                    , Children =
                      {
                          FindField
                        , ReplaceField
                        , new WrapPanel { Orientation = Orientation.Horizontal, Children = { NextButton, ReplaceButton, ReplaceAllButton, CloseButton } }
                        , Status
                      }
                  };
        Opened += (_, _) => FindField.Focus();
    }

    private bool IsCurrent()
    {
        if (_isCurrent() && ReferenceEquals(_editor.Document, _document) && ReferenceEquals(_document.Version, _version)) return true;
        Status.Text = "The document changed. Close and reopen Find and replace.";
        return false;
    }

    private void FindNext()
    {
        if (!IsCurrent() || string.IsNullOrEmpty(FindField.Text)) return;
        var text = _document.Text;
        var start = Math.Min(text.Length, _editor.SelectionStart + _editor.SelectionLength);
        var offset = text.IndexOf(FindField.Text, start, StringComparison.OrdinalIgnoreCase);
        var wrapped = offset < 0;
        if (wrapped) offset = text.IndexOf(FindField.Text, StringComparison.OrdinalIgnoreCase);
        if (offset < 0)
        {
            Status.Text = "No match.";
            return;
        }
        _editor.Select(offset, FindField.Text.Length);
        _editor.ScrollToLine(_document.GetLineByOffset(offset).LineNumber);
        Status.Text = wrapped ? "Match selected; search wrapped." : "Match selected in editor.";
    }

    private void ReplaceOne()
    {
        if (!IsCurrent() || string.IsNullOrEmpty(FindField.Text)) return;
        if (_editor.SelectedText.Equals(FindField.Text, StringComparison.OrdinalIgnoreCase))
        {
            var source = _document.Text;
            var updated = source.Remove(_editor.SelectionStart, _editor.SelectionLength)
                                .Insert(_editor.SelectionStart, ReplaceField.Text ?? "");
            if (!CanReplace(source, updated)) return;
            _document.Replace(_editor.SelectionStart, _editor.SelectionLength, ReplaceField.Text ?? "");
            _version = _document.Version;
        }
        FindNext();
    }

    private void ReplaceAll()
    {
        if (!IsCurrent() || string.IsNullOrEmpty(FindField.Text)) return;
        var source = _document.Text;
        var updated = source.Replace(FindField.Text, ReplaceField.Text ?? "", StringComparison.OrdinalIgnoreCase);
        if (updated == source)
        {
            Status.Text = "No changes made.";
            return;
        }
        if (!CanReplace(source, updated)) return;
        _document.Replace(0, _document.TextLength, updated);
        _version = _document.Version;
        Status.Text = "All matches replaced; use Undo to restore.";
    }

    private bool CanReplace(string source, string updated)
    {
        if (_canReplace(source, updated)) return true;
        Status.Text = "The replacement changes protected document information. No changes were made.";
        return false;
    }
}
