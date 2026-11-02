using System.ComponentModel;
using System.Collections.ObjectModel;

namespace Axiom.Core;

public sealed class WorkspaceTreeNode(string                           name
                                    , string                           relativePath
                                    , bool                             isDocument
                                    , IReadOnlyList<WorkspaceTreeNode> children
                                    , DocumentHeading?                 heading = null
                                    , bool                             placeholder = false) : INotifyPropertyChanged
{
    public string Name { get; } = name;
    public string RelativePath { get; } = relativePath;
    public bool IsDocument { get; } = isDocument;
    public ObservableCollection<WorkspaceTreeNode> Children { get; } = new(children);
    public DocumentHeading? Heading { get; } = heading;
    public bool IsPlaceholder { get; } = placeholder;
    public string? SourceFingerprint { get; set; }
    public Action<WorkspaceTreeNode>? ExpansionChanged { get; set; }
    public bool IsFileSystemItem => Heading is null && !IsPlaceholder;
    public bool IsFolder => !IsDocument && IsFileSystemItem;
    public string Description
    {
        get
        {
            if (Heading is { } entry) return $"Heading {entry.Level}, line {entry.Source.LineNumber}: {Name}";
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
