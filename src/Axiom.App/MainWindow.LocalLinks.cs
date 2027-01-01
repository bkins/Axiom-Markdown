using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task FollowLocalDocumentLinkAsync(string destination, EditorTab source, bool wiki)
    {
        if (wiki && Uri.UnescapeDataString(destination[WikiLinkResolver.Prefix.Length..]) is { } localHeading && localHeading.StartsWith('#'))
        {
            await NavigateDestinationAsync(localHeading, source);
            return;
        }
        var originalFolder = _folder;
        var originalPath = source.Session.Path;
        var originalText = source.Session.Text;
        var root = originalFolder;
        if (originalPath is not null && (root is null || !WorkspacePathBoundary.Contains(root, originalPath))) root = Path.GetDirectoryName(originalPath);
        if (root is null)
        {
            _status.Text = "Save the document or open a workspace before following local links.";
            return;
        }
        var sourcePath = originalPath ?? Path.Combine(root, "__unsaved_document__.md");
        var reader = new MarkdownLinkTargetReader(_files);
        DocumentStructure? OpenStructure(string path)
        {
            var open = Documents.FirstOrDefault(tab => SamePath(tab.Session.Path, path));
            return open is null ? null : new MarkdownStructureService().Parse(open.Session.Text);
        }
        MarkdownLinkResolution result;
        if (wiki)
        {
            var catalog = await new WorkspaceWikiLinkService(_files, reader).BuildAsync(root, OpenStructure, _lifetime.Token);
            if (!SourceIsCurrent()) return;
            result = catalog.Resolve(sourcePath, destination);
            if (result.Status == MarkdownLinkResolutionStatus.Ambiguous && result.Candidates.Count > 0)
            {
                var choice = await new WorkbenchDocumentChoiceWindow(root, result.Candidates)
                {
                    RequestedThemeVariant = RequestedThemeVariant
                }.ShowDialog<string?>(this);
                if (choice is null || !SourceIsCurrent()) return;
                var decoded = Uri.UnescapeDataString(destination[WikiLinkResolver.Prefix.Length..]);
                var separator = decoded.IndexOf('#');
                var selected = Path.GetRelativePath(root, choice).Replace('\\', '/') + (separator < 0 ? "" : decoded[separator..]);
                result = catalog.Resolve(sourcePath, WikiLinkResolver.Prefix + Uri.EscapeDataString(selected));
            }
        }
        else
        {
            result = await new MarkdownLinkResolver(reader).ResolveAsync(root, sourcePath, CompleteMarkdownExtension(destination), OpenStructure, _lifetime.Token);
        }
        if (!SourceIsCurrent()) return;
        if (result.Status == MarkdownLinkResolutionStatus.MissingHeading)
        {
            var choice = await ChoiceDialog.ShowAsync(this, "Heading not found", result.Message, "Open document", "Cancel");
            if (choice != "Open document" || !SourceIsCurrent()) return;
        }
        else if (result.Status != MarkdownLinkResolutionStatus.Resolved)
        {
            _status.Text = result.Message;
            return;
        }
        var confirmed = await reader.ReadAsync(root, result.TargetPath!, _lifetime.Token);
        if (!SourceIsCurrent()) return;
        if (confirmed.Status != MarkdownLinkResolutionStatus.Resolved)
        {
            _status.Text = confirmed.Message;
            return;
        }
        var departure = await CaptureNavigationLocationAsync(source);
        if (!SourceIsCurrent()) return;
        await OpenAsync(result.TargetPath!);
        if (Current is not { } target || !SamePath(target.Session.Path, result.TargetPath!)) return;
        var structure = new MarkdownStructureService().Parse(target.Session.Text);
        var offset = result.Status == MarkdownLinkResolutionStatus.Resolved && result.Fragment is { Length: > 0 } fragment
            ? structure.FindHeading(fragment)?.Source.Offset ?? 0 : 0;
        target.Editor.Select(offset, 0);
        target.Editor.CaretOffset = offset;
        target.Editor.ScrollToLine(target.Editor.Document.GetLineByOffset(offset).LineNumber);
        target.Editor.TextArea.Focus();
        _pendingLocationPreview = (target, target.Session.Text, offset);
        await RestoreLocationPreviewAsync(target);
        _locationHistory.RecordDeparture(departure);
        _status.Text = result.Status == MarkdownLinkResolutionStatus.MissingHeading
            ? "Opened the document; the requested heading is missing."
            : "Followed local Markdown link; working buffers retained.";
        RefreshFeatureMenus();

        bool SourceIsCurrent()
        {
            return ReferenceEquals(Current, source) && source.Session.Path == originalPath
                && source.Session.Text == originalText && _folder == originalFolder;
        }
    }

    private static string CompleteMarkdownExtension(string destination)
    {
        var separator = destination.IndexOf('#');
        var path = separator < 0 ? destination : destination[..separator];
        return path.Length > 0 && Path.GetExtension(Uri.UnescapeDataString(path)).Length == 0
            ? path + ".md" + (separator < 0 ? "" : destination[separator..]) : destination;
    }
}
