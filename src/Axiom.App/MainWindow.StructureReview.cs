using Avalonia.Controls;
using Avalonia.Interactivity;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyStructureForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Structure.md");
        const string saved = "# Start\n\n### Nested\n\n## Other item\n\n[Local](Other.md)\n\n- [ ] Inspect this task\n\n```csharp\nvar retained = 1;\n```\n\n| One | Two |\n|---|---|\n| A | B |\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        var document = tab.Editor.Document;
        await PreviewConditionForReviewAsync(tab, "document.querySelector('h3') !== null");
        await WaitForLocationAcknowledgmentForReviewAsync(tab);
        var rendered = tab.Structure;
        tab.Editor.AppendText("\n## Unsaved heading\n");
        _previewTimer.Stop();
        RefreshOutline();
        checks["OutlineUsesUnsavedHeadingsWithoutAcknowledgingAnOldPreview"] = _outline.Items.OfType<DocumentHeading>().Any(heading => heading.Text == "Unsaved heading")
            && ReferenceEquals(rendered, tab.Structure) && tab.Structure!.SourceText != tab.Session.Text && !PreviewAtCaretAvailability().Enabled;
        var previousHeading = _outline.Items.OfType<DocumentHeading>().Single(heading => heading.Text == "Nested");
        tab.Editor.Document.Insert(0, "intro\n\n");
        _previewTimer.Stop();
        var beforeStale = tab.Editor.CaretOffset;
        _outline.SelectedItem = previousHeading;
        checks["StaleOutlineSelectionRefreshesWithoutMovingTheCaret"] = tab.Editor.CaretOffset == beforeStale
            && _status.Text!.StartsWith("Outline refreshed", StringComparison.Ordinal);
        var nested = _outline.Items.OfType<DocumentHeading>().Single(heading => heading.Text == "Nested");
        _outline.SelectedItem = nested;
        checks["CurrentNestedHeadingNavigatesItsExactOffsetAndEditorFocus"] = tab.Editor.CaretOffset == nested.Source.Offset && tab.Editor.TextArea.IsKeyboardFocusWithin;
        var otherHeading = _outline.Items.OfType<DocumentHeading>().Single(heading => heading.Text == "Other item");
        _outline.SelectedItem = otherHeading;
        checks["SelectingOtherOutlineItemNavigatesItsExactOffsetAndEditorFocus"] = tab.Editor.CaretOffset == otherHeading.Source.Offset
            && tab.Editor.TextArea.IsKeyboardFocusWithin;
        var operation = ShowDocumentStructureAsync();
        var browser = await WaitForLinkDialogForReviewAsync<WorkbenchStructureBrowserWindow<DocumentStructureNode>>();
        var kinds = browser.Nodes.Items.OfType<DocumentStructureNode>().Select(node => node.Kind).Distinct().ToArray();
        checks["SharedBrowserContainsAllBackedCurrentBufferKinds"] = Enum.GetValues<DocumentStructureNodeKind>().All(kinds.Contains)
            && !browser.NavigateButton.IsEnabled;
        var task = browser.Nodes.Items.OfType<DocumentStructureNode>().Single(node => node.Kind == DocumentStructureNodeKind.Task);
        browser.Nodes.SelectedItem = task;
        browser.NavigateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["TaskNavigationSelectsItsExactSourceSpanWithoutEditing"] = tab.Editor.SelectedText == tab.Session.Text.Substring(task.Source.Offset, task.Source.Length)
            && tab.Editor.SelectedText.Contains("Inspect this task", StringComparison.Ordinal) && tab.Editor.TextArea.IsKeyboardFocusWithin;
        operation = ShowDocumentStructureAsync();
        browser = await WaitForLinkDialogForReviewAsync<WorkbenchStructureBrowserWindow<DocumentStructureNode>>();
        var code = browser.Nodes.Items.OfType<DocumentStructureNode>().Single(node => node.Kind == DocumentStructureNodeKind.Code);
        tab.Editor.Document.Insert(0, "second intro\n\n");
        _previewTimer.Stop();
        var shiftedSource = tab.Session.Text;
        browser.Nodes.SelectedItem = code;
        browser.NavigateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["OrdinaryEditsReconcileTheSelectedNodeToItsCurrentExactSpan"] = tab.Editor.SelectedText.Contains("var retained = 1", StringComparison.Ordinal)
            && tab.Editor.SelectionStart > code.Source.Offset && tab.Session.Text == shiftedSource;
        operation = ShowDocumentStructureAsync();
        browser = await WaitForLinkDialogForReviewAsync<WorkbenchStructureBrowserWindow<DocumentStructureNode>>();
        task = browser.Nodes.Items.OfType<DocumentStructureNode>().Single(node => node.Kind == DocumentStructureNodeKind.Task);
        tab.Editor.Document.Remove(task.Source.Offset, task.Source.Length);
        _previewTimer.Stop();
        var removedSource = tab.Session.Text;
        var removedCaret = tab.Editor.CaretOffset;
        browser.Nodes.SelectedItem = task;
        browser.NavigateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["RemovedStructureNodeIsRefusedWithoutSelectingAnotherSpan"] = tab.Session.Text == removedSource && tab.Editor.CaretOffset == removedCaret
            && _status.Text!.Contains("changed or became ambiguous", StringComparison.Ordinal);
        operation = ShowDocumentStructureAsync();
        browser = await WaitForLinkDialogForReviewAsync<WorkbenchStructureBrowserWindow<DocumentStructureNode>>();
        var firstNode = browser.Nodes.Items.OfType<DocumentStructureNode>().First();
        var secondPath = Path.Combine(root, "Other.md");
        await File.WriteAllTextAsync(secondPath, "# Other\n");
        await OpenAsync(secondPath);
        var second = Current!;
        browser.Nodes.SelectedItem = firstNode;
        browser.NavigateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["ChangedDocumentInvalidatesTheOpenStructureSelection"] = ReferenceEquals(Current, second) && second.Session.Text == "# Other\n"
            && tab.Session.Text == removedSource && _status.Text!.StartsWith("Document changed", StringComparison.Ordinal);
        _tabs.SelectedItem = tab;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionLength;
        operation = ShowDocumentStructureAsync();
        browser = await WaitForLinkDialogForReviewAsync<WorkbenchStructureBrowserWindow<DocumentStructureNode>>();
        browser.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["ClosingStructureLeavesCaretSelectionDirtyBufferAndUndoIntact"] = tab.Editor.CaretOffset == caret && tab.Editor.SelectionLength == selection
            && tab.Session.Text == removedSource && tab.Session.IsDirty && tab.Editor.CanUndo && ReferenceEquals(document, tab.Editor.Document);
        checks["OutlineAndStructureNeverSaveMarkdown"] = await File.ReadAllTextAsync(path) == saved && await File.ReadAllTextAsync(secondPath) == "# Other\n";
        return checks;
    }
}
