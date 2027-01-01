using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using AvaloniaEdit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPreviewScrollTests
{
    [Theory]
    [InlineData("null")]
    [InlineData("invalid")]
    [InlineData("[]")]
    [InlineData("{\"counter\":-1,\"offset\":1}")]
    [InlineData("{\"counter\":1,\"offset\":-1}")]
    [InlineData("{\"counter\":\"1\",\"offset\":1}")]
    [InlineData("{\"counter\":1}")]
    public void InvalidSnapshotsCannotDriveEditorNavigation(string value)
    {
        Assert.Null(WorkbenchPreviewScrollSnapshot.Parse(value));
    }

    [Fact]
    public void NativeObjectAndStringWrappedSnapshotsHaveTheSameMeaning()
    {
        const string value = "{\"counter\":5,\"offset\":800}";
        Assert.Equal(new WorkbenchPreviewScrollSnapshot(5, 800), WorkbenchPreviewScrollSnapshot.Parse(value));
        Assert.Equal(WorkbenchPreviewScrollSnapshot.Parse(value), WorkbenchPreviewScrollSnapshot.Parse(JsonSerializer.Serialize(value)));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LateRepliesAndConcurrentTicksCannotNavigateAnotherContext(bool changeToken)
    {
        var editor = new TextEditor { Text = string.Join('\n', Enumerable.Range(1, 120).Select(index => "Line " + index)) };
        var owner = ShowEditor(editor);
        try
        {
            var identity = new object();
            var current = new WorkbenchPreviewScrollContext(editor, "original", editor.Text, identity);
            var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var calls = 0;
            var errors = new List<Exception>();
            using var controller = new WorkbenchPreviewScrollController(() => current, _ =>
            {
                calls++;
                return completion.Task;
            }, errors.Add);
            controller.Attach(editor);
            controller.SetEnabled(true);
            controller.EditorScrollPending = false;
            var pending = controller.SynchronizeAsync();
            await controller.SynchronizeAsync();
            Assert.Equal(1, calls);
            current = new(editor, changeToken ? "replacement" : "original", editor.Text, changeToken ? identity : new object());
            completion.SetResult("{\"counter\":1,\"offset\":700}");
            await pending;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, editor.TextArea.TextView.VerticalOffset);
            Assert.Empty(errors);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task PreviewMotionDoesNotEchoAndPreservedCountersDoNotReplayDuringRefresh()
    {
        var editor = new TextEditor { Text = string.Join('\n', Enumerable.Range(1, 120).Select(index => "Line " + index)) };
        var owner = ShowEditor(editor);
        try
        {
            var current = new WorkbenchPreviewScrollContext(editor, "original", editor.Text, new object());
            var errors = new List<Exception>();
            var response = "{\"counter\":1,\"offset\":700}";
            using var controller = new WorkbenchPreviewScrollController(() => current, _ => Task.FromResult<string?>(response), errors.Add, () => 1000);
            controller.Attach(editor);
            controller.SetEnabled(true);
            controller.EditorScrollPending = false;
            await controller.SynchronizeAsync();
            Dispatcher.UIThread.RunJobs();
            owner.UpdateLayout();
            Assert.Empty(errors);
            var scrolling = (Avalonia.Controls.Primitives.ILogicalScrollable)editor.TextArea.TextView;
            Assert.True(editor.TextArea.TextView.VerticalOffset > 0,
                $"Offset={editor.TextArea.TextView.VerticalOffset}; extent={scrolling.Extent}; viewport={scrolling.Viewport}; editor={editor.Bounds}");
            Assert.False(controller.EditorScrollPending);
            var previous = editor.TextArea.TextView.VerticalOffset;
            controller.Reset(resetUserCounter: false);
            current = current with { Token = "live-refresh" };
            response = "{\"counter\":1,\"offset\":0}";
            await controller.SynchronizeAsync();
            Assert.Equal(previous, editor.TextArea.TextView.VerticalOffset);
            Assert.Empty(errors);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("disable")]
    [InlineData("reset")]
    [InlineData("toggle")]
    public async Task LateRepliesCannotNavigateAfterSynchronizationIsInvalidated(string action)
    {
        var editor = new TextEditor { Text = string.Join('\n', Enumerable.Range(1, 120).Select(index => "Line " + index)) };
        var owner = ShowEditor(editor);
        try
        {
            var context = new WorkbenchPreviewScrollContext(editor, "original", editor.Text, new object());
            var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var errors = new List<Exception>();
            using var controller = new WorkbenchPreviewScrollController(() => context, _ => completion.Task, errors.Add);
            controller.SetEnabled(true);
            controller.EditorScrollPending = false;
            var pending = controller.SynchronizeAsync();
            if (action == "reset") controller.Reset();
            else controller.SetEnabled(false);
            if (action == "toggle") controller.SetEnabled(true);
            completion.SetResult("{\"counter\":1,\"offset\":700}");
            await pending;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, editor.TextArea.TextView.VerticalOffset);
            Assert.Empty(errors);
        }
        finally
        {
            owner.Close();
        }
    }

    private static Window ShowEditor(TextEditor editor)
    {
        var owner = new Window
                    {
                        Width   = 400
                      , Height  = 180
                      , Content = editor
                    };
        owner.Show();
        owner.UpdateLayout();
        editor.TextArea.TextView.EnsureVisualLines();
        return owner;
    }
}
