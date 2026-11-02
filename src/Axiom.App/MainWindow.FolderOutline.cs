using System.Security.Cryptography;
using System.Text;
using Avalonia.Threading;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly SemaphoreSlim _folderOutlineReadGate = new(1, 1);
    private readonly Dictionary<string, WorkspaceTreeNode> _folderOutlineDocuments = new(WorkspacePathBoundary.Comparer);
    private readonly Dictionary<string, Dictionary<(int Level, string Text, int Occurrence), bool>> _folderHeadingExpansion = new(WorkspacePathBoundary.Comparer);
    private long _folderOutlineGeneration;

    private void InitializeFolderOutlines(IReadOnlyList<WorkspaceTreeNode> roots)
    {
        _folderOutlineGeneration++;
        _folderOutlineDocuments.Clear();
        foreach (var node in EnumerateFolderNodes(roots).Where(node => node.IsDocument).ToArray())
        {
            _folderOutlineDocuments[node.RelativePath] = node;
            node.Children.Add(new("Expand to load headings", node.RelativePath, false, [], placeholder: true));
            node.ExpansionChanged = expanded =>
            {
                if (expanded.IsExpanded) Dispatcher.UIThread.Post(async () => await LoadFolderOutlineAsync(expanded));
            };
        }
    }

    private void RememberFolderHeadingExpansion(WorkspaceTreeNode document)
    {
        var headings = EnumerateFolderNodes(document.Children).Where(node => node.Heading is not null).ToArray();
        if (headings.Length == 0) return;
        var expansion = new Dictionary<(int Level, string Text, int Occurrence), bool>();
        var occurrences = new Dictionary<(int Level, string Text), int>();
        foreach (var node in headings)
        {
            var identity = (node.Heading!.Level, node.Name);
            occurrences.TryGetValue(identity, out var occurrence);
            expansion[(identity.Level, identity.Name, occurrence)] = node.IsExpanded;
            occurrences[identity] = occurrence + 1;
        }
        _folderHeadingExpansion[document.RelativePath] = expansion;
    }

    private void SetFolderHeadings(WorkspaceTreeNode document, DocumentStructure structure)
    {
        RememberFolderHeadingExpansion(document);
        _folderHeadingExpansion.TryGetValue(document.RelativePath, out var expansion);
        var occurrences = new Dictionary<(int Level, string Text), int>();
        var fingerprint = FolderOutlineFingerprint(structure.SourceText);
        var headings = WorkbenchHeadingTree.Build(structure.Headings, entry => entry.Level, entry =>
        {
            var identity = (entry.Level, entry.Text);
            occurrences.TryGetValue(identity, out var occurrence);
            occurrences[identity] = occurrence + 1;
            return new WorkspaceTreeNode(entry.Text, document.RelativePath, false, [], entry)
            {
                SourceFingerprint = fingerprint
              , IsExpanded        = expansion is null || !expansion.TryGetValue((entry.Level, entry.Text, occurrence), out var expanded) || expanded
            };
        }, (parent, child) => parent.Children.Add(child));
        document.Children.Clear();
        foreach (var heading in headings) document.Children.Add(heading);
    }

    private async Task LoadFolderOutlineAsync(WorkspaceTreeNode document)
    {
        if (!document.IsDocument || _folder is not { } root) return;
        var generation = _folderOutlineGeneration;
        try
        {
            await _folderOutlineReadGate.WaitAsync(_lifetime.Token);
            try
            {
                if (!FolderOutlineIsCurrent(root, document, generation)) return;
                var path = _workspaceOperations.Resolve(root, document.RelativePath);
                var tab = Documents.FirstOrDefault(tab => SamePath(tab.Session.Path, path));
                if (tab is not null)
                {
                    SetFolderHeadings(document, GetLiveStructure(tab));
                    return;
                }
                var result = await new MarkdownLinkTargetReader(_files).ReadAsync(root, path, _lifetime.Token);
                if (!FolderOutlineIsCurrent(root, document, generation)) return;
                if (result.Status != MarkdownLinkResolutionStatus.Resolved || result.Text is null)
                {
                    ShowFolderOutlineUnavailable(document);
                    return;
                }
                var structure = await Task.Run(() => new MarkdownStructureService().Parse(result.Text), _lifetime.Token);
                if (!FolderOutlineIsCurrent(root, document, generation)) return;
                tab = Documents.FirstOrDefault(tab => SamePath(tab.Session.Path, path));
                SetFolderHeadings(document, tab is null ? structure : GetLiveStructure(tab));
            }
            finally
            {
                _folderOutlineReadGate.Release();
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception)
        {
            if (FolderOutlineIsCurrent(root, document, generation)) ShowFolderOutlineUnavailable(document);
        }
    }

    private bool FolderOutlineIsCurrent(string root, WorkspaceTreeNode document, long generation)
    {
        return !_closing && !_lifetime.IsCancellationRequested && SamePath(_folder, root) && generation == _folderOutlineGeneration
            && _folderOutlineDocuments.TryGetValue(document.RelativePath, out var current) && ReferenceEquals(document, current);
    }

    private static void ShowFolderOutlineUnavailable(WorkspaceTreeNode document)
    {
        document.Children.Clear();
        document.Children.Add(new("Headings unavailable; collapse and expand to retry", document.RelativePath, false, [], placeholder: true));
    }

    private void RefreshCurrentFolderOutline(EditorTab tab)
    {
        if (_folder is not { } root || tab.Session.Path is not { } path || !WorkspacePathBoundary.Contains(root, path)) return;
        if (_folderOutlineDocuments.TryGetValue(Path.GetRelativePath(root, path), out var document) && document.IsExpanded)
        {
            SetFolderHeadings(document, GetLiveStructure(tab));
        }
    }

    private static string FolderOutlineFingerprint(string text)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
