using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly MarkdownStructureService _liveStructureParser = new();
    private EditorTab? _outlineOwner;
    private string? _outlineSource;

    private void RefreshCodeColoring(EditorTab tab)
    {
        tab.CodeColorizer.Update(CSharpFenceTokenBuilder.Build(GetLiveStructure(tab)));
        tab.Editor.TextArea.TextView.Redraw();
    }

    private DocumentStructure GetLiveStructure(EditorTab tab)
    {
        if (tab.LiveStructure is not { } current || current.SourceText != tab.Session.Text)
        {
            tab.LiveStructure = _liveStructureParser.Parse(tab.Session.Text, tab.LiveStructure);
        }
        return tab.LiveStructure;
    }

    private async Task ShowDocumentStructureAsync()
    {
        if (Current is not { } tab) return;
        var structure = GetLiveStructure(tab);
        var window = new WorkbenchStructureBrowserWindow<DocumentStructureNode>(structure.Nodes, node => new WorkbenchStructureRow(node.Kind.ToString()
                                                                                                                               , node.Text
                                                                                                                               , node.Source.LineNumber
                                                                                                                               , node.Source.ColumnNumber
                                                                                                                               , node.Source.Length
                                                                                                                               , node.Checked))
                     {
                         RequestedThemeVariant = RequestedThemeVariant
                     };
        var selected = await window.ShowDialog<DocumentStructureNode?>(this);
        if (selected is null) return;
        if (!ReferenceEquals(Current, tab))
        {
            _status.Text = "Document changed while browsing structure; source retained.";
            return;
        }
        var current = GetLiveStructure(tab).Nodes.FirstOrDefault(node => node.NodeId == selected.NodeId);
        if (current is null)
        {
            _status.Text = "This structure node changed or became ambiguous. Open the structure browser again.";
            return;
        }
        tab.Editor.Select(current.Source.Offset, current.Source.Length);
        tab.Editor.CaretOffset = current.Source.Offset;
        tab.Editor.ScrollToLine(current.Source.LineNumber);
        tab.Editor.TextArea.Focus();
        _status.Text = "Selected " + current.Kind + " source at line " + current.Source.LineNumber;
    }

    private void RefreshOutline()
    {
        _outlineOwner = Current;
        _outlineSource = Current?.Session.Text;
        _outline.ItemsSource = Current is { } tab ? GetLiveStructure(tab).Headings : null;
    }
}
