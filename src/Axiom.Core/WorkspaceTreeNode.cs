using System.ComponentModel;

namespace Axiom.Core;

public sealed class WorkspaceTreeNode(string                           name
                                    , string                           relativePath
                                    , bool                             isDocument
                                    , IReadOnlyList<WorkspaceTreeNode> children) : INotifyPropertyChanged
{
    public string Name { get; } = name;
    public string RelativePath { get; } = relativePath;
    public bool IsDocument { get; } = isDocument;
    public IReadOnlyList<WorkspaceTreeNode> Children { get; } = children;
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
        }
    }
}
