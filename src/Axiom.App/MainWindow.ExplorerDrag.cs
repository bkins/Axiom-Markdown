using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private static readonly DataFormat<string> ExplorerMoveFormat = DataFormat.CreateStringApplicationFormat("AxiomMarkdown.WorkspaceMove");
    private PointerPressedEventArgs? _explorerDragPress;
    private WorkspaceTreeNode? _explorerDragNode;
    private Point _explorerDragOrigin;
    private string? _explorerDragToken;
    private string? _explorerDragRoot;
    private TreeViewItem? _explorerDropTarget;
    private bool _explorerDragging;
    private bool _suppressExplorerOpen;
    private readonly DispatcherTimer _explorerScrollTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private ScrollViewer? _explorerScrollViewer;
    private int _explorerScrollDirection;
    private bool? _explorerDocumentExpandedBeforePress;
    private void InitializeExplorerDrag()
    {
        _folderFiles.AddHandler(PointerPressedEvent
                              , ExplorerPointerPressed
                              , RoutingStrategies.Tunnel
                              , handledEventsToo: true);
        _folderFiles.AddHandler(PointerMovedEvent
                              , ExplorerPointerMoved
                              , RoutingStrategies.Tunnel
                              , handledEventsToo: true);
        _folderFiles.AddHandler(PointerReleasedEvent
                              , ExplorerPointerReleased
                              , RoutingStrategies.Tunnel
                              , handledEventsToo: true);
        _folderFiles.AddHandler(InputElement.DoubleTappedEvent
                              , ExplorerDocumentDoubleTapped
                              // DoubleTapped bubbles after TreeViewItem class handling; restore its prior expansion state.
                              , RoutingStrategies.Bubble
                              , handledEventsToo: true);
        DragDrop.SetAllowDrop(_folderFiles, true);
        _folderFiles.AddHandler(DragDrop.DragOverEvent, ExplorerDragOver);
        _folderFiles.AddHandler(DragDrop.DropEvent, ExplorerDrop);
        _folderFiles.AddHandler(DragDrop.DragLeaveEvent, (_, _) => ClearExplorerDropTarget());
        _explorerScrollTimer.Tick += (_, _) =>
        {
            var explorerOwned = _explorerDragToken is not null && _folder == _explorerDragRoot;
            var tabOwned = _tabDragController?.ActiveSession?.Context is TabFolderDragContext context && context.WorkspaceRoot is not null && WorkspacePathBoundary.Comparer.Equals(context.WorkspaceRoot, _folder);
            if ((!explorerOwned && !tabOwned) || _busy || _closing || _explorerScrollViewer is null)
            {
                _explorerScrollTimer.Stop();
                return;
            }

            var maximum = Math.Max(0, _explorerScrollViewer.Extent.Height - _explorerScrollViewer.Viewport.Height);
            _explorerScrollViewer.Offset = new Vector(_explorerScrollViewer.Offset.X
                                                    , Math.Clamp(_explorerScrollViewer.Offset.Y + _explorerScrollDirection * 16
                                                               , 0
                                                               , maximum));
        };
        Closed += (_, _) => ClearExplorerDropTarget();
    }

    private void ExplorerPointerPressed(object?                 sender
                                      , PointerPressedEventArgs eventArgs)
    {
        _explorerDragPress    = null;
        _suppressExplorerOpen = false;
        var pressedNode = ExplorerItem(eventArgs.Source)?.DataContext as WorkspaceTreeNode;
        _explorerDocumentExpandedBeforePress = pressedNode is { IsDocument: true } ? pressedNode.IsExpanded : null;
        if (_busy || _closing || _folder is null || _folderFiles.SelectedItems.Count > 1 || eventArgs.KeyModifiers != KeyModifiers.None || !eventArgs.GetCurrentPoint(_folderFiles).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (eventArgs.Source is Control control && (control is ToggleButton || control.GetVisualAncestors().OfType<ToggleButton>().Any()))
        {
            return;
        }

        if (pressedNode is not { IsFileSystemItem: true } node)
        {
            return;
        }

        _explorerDragNode   = node;
        _explorerDragRoot   = _folder;
        _explorerDragOrigin = eventArgs.GetPosition(_folderFiles);
        _explorerDragPress  = eventArgs;
    }

    private void ExplorerDocumentDoubleTapped(object?         sender
                                            , TappedEventArgs eventArgs)
    {
        if (ExplorerItem(eventArgs.Source)?.DataContext is not WorkspaceTreeNode { IsDocument: true } document)
        {
            return;
        }

        var expanded = _explorerDocumentExpandedBeforePress ?? document.IsExpanded;
        document.IsExpanded = expanded;
        eventArgs.Handled = true;
        Dispatcher.UIThread.Post(() =>
        {
            if (_folderOutlineDocuments.TryGetValue(document.RelativePath, out var current) && ReferenceEquals(current, document))
            {
                document.IsExpanded = expanded;
            }
        });
    }

    private async void ExplorerPointerReleased(object?                  sender
                                             , PointerReleasedEventArgs eventArgs)
    {
        var node = _explorerDragNode;
        var root = _explorerDragRoot;
        var releasedNode = ExplorerItem(eventArgs.Source)?.DataContext as WorkspaceTreeNode;
        _explorerDragPress = null;
        _explorerDragNode  = null;
        if (_explorerDragging || _suppressExplorerOpen || _busy || _closing || node is not { IsDocument: true }
            || !ReferenceEquals(node, releasedNode) || root is null || !SamePath(_folder, root))
        {
            return;
        }

        await OpenSelectedFolderDocumentAsync();
    }

    private async void ExplorerPointerMoved(object?          sender
                                          , PointerEventArgs eventArgs)
    {
        if (_explorerDragging || _explorerDragPress is not { } press || _explorerDragNode is null || !eventArgs.GetCurrentPoint(_folderFiles).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var distance = eventArgs.GetPosition(_folderFiles) - _explorerDragOrigin;
        if (Math.Abs(distance.X) < 6 && Math.Abs(distance.Y) < 6)
        {
            return;
        }

        _explorerDragging     = true;
        _suppressExplorerOpen = true;
        _explorerDragToken    = Guid.NewGuid().ToString("N");
        using var transfer = new DataTransfer();
        var item = new DataTransferItem();
        item.Set(ExplorerMoveFormat, _explorerDragToken);
        transfer.Add(item);
        try
        {
            await DragDrop.DoDragDropAsync(press, transfer, DragDropEffects.Move);
        }
        catch (Exception error)
        {
            _status.Text = "Drag did not complete: " + error.Message;
        }
        finally
        {
            _explorerDragging  = false;
            _explorerDragToken = null;
            _explorerDragPress = null;
            _explorerDragNode  = null;
            ClearExplorerDropTarget();
        }
    }

    private string? ExplorerDropFolder(DragEventArgs eventArgs)
    {
        if (_busy || _closing || _explorerDragToken is null || _folder != _explorerDragRoot || eventArgs.DataTransfer.TryGetValue(ExplorerMoveFormat) != _explorerDragToken)
        {
            return null;
        }

        return ExplorerDropTargetFolder(eventArgs);
    }

    private static string? ExplorerDropTargetFolder(DragEventArgs eventArgs)
    {
        var item = ExplorerItem(eventArgs.Source);
        return item is null ? "" : item.DataContext is WorkspaceTreeNode { IsFolder: true } folder ? folder.RelativePath : null;
    }

    private bool CanDropExplorerItem(string folderRelative)
    {
        if (_folder is not { } root || _explorerDragNode is not { } node)
        {
            return false;
        }

        try
        {
            var source = _workspaceOperations.Resolve(root, node.RelativePath);
            var destination = _workspaceOperations.Resolve(root, Path.Combine(folderRelative, node.Name));
            return !WorkspacePathBoundary.Contains(source, destination, includeRoot: true) && !File.Exists(destination) && !Directory.Exists(destination);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private void ExplorerDragOver(object?       sender
                                , DragEventArgs eventArgs)
    {
        eventArgs.Handled = true;
        ClearExplorerDropTarget();
        var tabPayload = eventArgs.DataTransfer.Contains(WorkbenchTabDragController<EditorTab>.Format);
        var tabSession = tabPayload ? FindTabFolderSession(eventArgs) : null;
        var folder = tabPayload ? tabSession is null ? null : ExplorerDropTargetFolder(eventArgs) : ExplorerDropFolder(eventArgs);
        var valid = folder is not null && (tabPayload ? tabSession is not null && CanDropSavedTab(tabSession.Source, folder) : CanDropExplorerItem(folder));
        eventArgs.DragEffects = valid ? DragDropEffects.Move : DragDropEffects.None;
        if (eventArgs.DragEffects != DragDropEffects.Move)
        {
            if (tabPayload) _status.Text = "Use a saved clean Markdown tab and an available destination folder; nothing was moved.";
            return;
        }

        _explorerDropTarget = ExplorerItem(eventArgs.Source);
        _explorerDropTarget?.Classes.Add("move-target");
        if (_explorerDropTarget is not null)
        {
            _explorerDropTarget.IsExpanded = true;
        }

        _status.Text          = (tabPayload ? "Move saved tab into " : "Move into ") + (folder!.Length == 0 ? "workspace root" : folder) + " — confirmation follows on drop.";
        _explorerScrollViewer = _folderFiles.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (_explorerScrollViewer is not { } scroll)
        {
            return;
        }

        var point = eventArgs.GetPosition(scroll);
        _explorerScrollDirection = point.Y < 32 ? -1 : point.Y > scroll.Bounds.Height - 32 ? 1 : 0;
        if (_explorerScrollDirection != 0)
        {
            _explorerScrollTimer.Start();
        }
    }

    private async void ExplorerDrop(object?       sender
                                  , DragEventArgs eventArgs)
    {
        eventArgs.Handled = true;
        var tabPayload = eventArgs.DataTransfer.Contains(WorkbenchTabDragController<EditorTab>.Format);
        var tabSession = tabPayload ? FindTabFolderSession(eventArgs) : null;
        var folder = tabPayload ? tabSession is null ? null : ExplorerDropTargetFolder(eventArgs) : ExplorerDropFolder(eventArgs);
        var node = _explorerDragNode;
        var valid = folder is not null && (tabPayload ? tabSession is not null && CanDropSavedTab(tabSession.Source, folder) : CanDropExplorerItem(folder));
        ClearExplorerDropTarget();
        if (tabPayload)
        {
            if (valid && folder is not null && tabSession?.Context is TabFolderDragContext context)
            {
                await RunAsync(() => MoveSavedTabIntoFolderAsync(tabSession.Source, folder, context));
            }
            return;
        }
        if (!valid || node is null)
        {
            return;
        }

        await RunAsync(() => MoveExplorerItemAsync(node, Path.Combine(folder!, node.Name)));
    }

    private void ClearExplorerDropTarget()
    {
        _explorerScrollTimer.Stop();
        _explorerDropTarget?.Classes.Remove("move-target");
        _explorerDropTarget = null;
    }
}
