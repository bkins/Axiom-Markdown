using System.ComponentModel;
using System.Collections.ObjectModel;

namespace Axiom.Core;

public sealed class WorkspaceTreeNode(string                           name
                                    , string                           relativePath
                                    , bool                             isDocument
                                    , IReadOnlyList<WorkspaceTreeNode> children
                                    , DocumentHeading?                 heading = null
                                    , bool                             placeholder = false
                                    , bool                             group = false
                                    , bool                             pinned = false
                                    , bool                             pinAlias = false) : INotifyPropertyChanged
{
    public string Name { get; } = name;
    public string RelativePath { get; } = relativePath;
    public bool IsDocument { get; } = isDocument;
    public ObservableCollection<WorkspaceTreeNode> Children { get; } = new(children);
    public DocumentHeading? Heading { get; } = heading;
    public bool IsPlaceholder { get; } = placeholder;
    public bool IsGroup { get; } = group;
    public bool IsPinned { get; } = pinned;
    public bool IsPinAlias { get; } = pinAlias;
    public string? SourceFingerprint { get; set; }
    public Action<WorkspaceTreeNode>? ExpansionChanged { get; set; }
    public bool IsFileSystemItem => Heading is null && !IsPlaceholder && !IsGroup;
    public bool IsFolder => !IsDocument && IsFileSystemItem;
    public string Description
    {
        get
        {
            if (Heading is { } entry) return $"Heading {entry.Level}, line {entry.Source.LineNumber}: {Name}";
            if (IsGroup) return Name + " workspace documents";
            return IsPlaceholder ? Name : (IsDocument ? "Markdown document: " : "Folder: ") + RelativePath;
        }
    }
    private bool _isExpanded;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value) return;
            _isExpanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
            ExpansionChanged?.Invoke(this);
        }
    }
}
