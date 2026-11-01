using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchTabTests
{
    [AvaloniaFact]
    public void HeaderChangesRetainCapturedTargetAndRequestCloseWithoutOwningTheDocument()
    {
        var target = new object();
        var header = new WorkbenchTabHeader
                     {
                         Title        = "Draft.md *"
                       , IdentityText = "▤"
                       , Description  = "Retained dirty document"
                       , Tag          = target
                     };
        var requests = 0;
        header.CloseRequested += (sender, _) =>
        {
            Assert.Same(header, sender);
            Assert.Same(target, header.Tag);
            requests++;
        };
        header.Title = "Renamed.md *";
        header.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(1, requests);
        Assert.Equal("Renamed.md *", header.Title);
        Assert.Equal("Retained dirty document", ToolTip.GetTip(header));
        Assert.Same(target, header.Tag);
    }

    [AvaloniaFact]
    public void OverflowKeepsASeparateScrollbarAndUsableCloseControlAtTheEnd()
    {
        var headers = Enumerable.Range(0, 24).Select(index => new WorkbenchTabHeader
        {
            Title        = "Long document filename " + index
          , IdentityText = "▤"
        }).ToArray();
        var strip = new WorkbenchTabStrip { ItemsSource = headers };
        var body = new TextBox { Text = "unsaved editor content" };
        var layout = new Grid
                     {
                         RowDefinitions = new RowDefinitions("Auto,*")
                       , Children       = { strip, body }
                     };
        Grid.SetRow(body, 1);
        var owner = new Window
                    {
                        Width   = 480
                      , Height  = 220
                      , Content = layout
                    };
        owner.Show();
        try
        {
            owner.UpdateLayout();
            var scrolling = strip.GetVisualDescendants().OfType<ScrollViewer>().Single();
            Assert.True(scrolling.Extent.Width > scrolling.Viewport.Width);
            Assert.True(strip.Bounds.Height >= headers[0].Bounds.Height + 10);
            strip.SelectedItem = headers[^1];
            strip.ScrollIntoView(headers[^1]);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            owner.UpdateLayout();
            Assert.True(scrolling.Offset.X > 0);
            Assert.True(headers[^1].CloseButton.Bounds.Width >= 28);
            Assert.True(headers[^1].CloseButton.Bounds.Height >= 28);
            Assert.True(body.Bounds.Height > 0);
            Assert.Equal("unsaved editor content", body.Text);
        }
        finally
        {
            owner.Close();
        }
    }
}
