using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task OpenFolderTreeNodeAsync(WorkspaceTreeNode node)
    {
        if (_folder is not { } root || node.IsPlaceholder || node.IsGroup || node.IsFolder) return;
        var path = _workspaceOperations.Resolve(root, node.RelativePath);
        var verified = await new MarkdownLinkTargetReader(_files).ReadAsync(root, path, _lifetime.Token);
        if (!SamePath(_folder, root) || verified.Status != MarkdownLinkResolutionStatus.Resolved)
        {
            _status.Text = "The selected document is unavailable; working buffers retained.";
            return;
        }
        var departure = Current is { } previous ? await CaptureNavigationLocationAsync(previous) : null;
        if (!SamePath(_folder, root)) return;
        await OpenAsync(path);
        if (!SamePath(_folder, root) || Current is not { } tab || !SamePath(tab.Session.Path, path)) return;
        if (node.Heading is not { } requested) return;
        var structure = GetLiveStructure(tab);
        var current = node.SourceFingerprint == FolderOutlineFingerprint(tab.Session.Text)
            ? structure.Headings.FirstOrDefault(heading => heading.Source.Offset == requested.Source.Offset && heading.Level == requested.Level && heading.Text == requested.Text)
            : null;
        if (current is null)
        {
            var matches = structure.Headings.Where(heading => heading.Level == requested.Level && heading.Text == requested.Text).ToArray();
            if (matches.Length == 1) current = matches[0];
        }
        if (current is null)
        {
            RefreshCurrentFolderOutline(tab);
            _status.Text = "The selected heading changed or became ambiguous. Expand the current outline and choose again; source retained.";
            return;
        }
        tab.Editor.Select(current.Source.Offset, 0);
        tab.Editor.CaretOffset = current.Source.Offset;
        tab.Editor.ScrollToLine(current.Source.LineNumber);
        tab.Editor.TextArea.Focus();
        _pendingLocationPreview = (tab, tab.Session.Text, current.Source.Offset);
        await RestoreLocationPreviewAsync(tab);
        _locationHistory.RecordDeparture(departure);
        _status.Text = "Navigated to heading at line " + current.Source.LineNumber + "; source and Undo retained.";
        RefreshFeatureMenus();
    }

    private WorkspaceTreeNode? FolderFileActionTarget(WorkspaceTreeNode? node)
    {
        if (node?.IsPlaceholder == true) return null;
        if (node?.Heading is null) return node;
        return FindFolderNode(_folderFiles.Items.OfType<WorkspaceTreeNode>(), node.RelativePath, true);
    }
}
