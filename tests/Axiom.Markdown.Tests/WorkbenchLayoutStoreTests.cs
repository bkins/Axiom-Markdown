using System.Text.Json;
using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class WorkbenchLayoutStoreTests
{
    [Fact]
    public void MissingLayoutUsesDefaultsWithoutCreatingState()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkdownLayout-" + Guid.NewGuid().ToString("N"));
        Assert.Equal(new MarkdownWorkbenchLayout(), new WorkbenchLayoutStore(root).Load());
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public void LayoutRoundTripsIndependentlyOfEditorPreferencesAndLeavesNoTemporaryFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkdownLayout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var editor = new EditorPreferencesStore(root);
            editor.Save(new MarkdownPreferences { CompactWorkbench = true });
            var editorBytes = File.ReadAllBytes(Path.Combine(root, "editor.json"));
            var expected = new MarkdownWorkbenchLayout(310, 280, 350, 400, 0.67, true);
            new WorkbenchLayoutStore(root).Save(expected);
            Assert.Equal(expected, new WorkbenchLayoutStore(root).Load());
            Assert.Equal(editorBytes, File.ReadAllBytes(Path.Combine(root, "editor.json")));
            Assert.Empty(Directory.GetFiles(root, "*.tmp"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void MalformedAndOutOfRangeLayoutsArePreservedWhenLoadingFails()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkdownLayout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "layout.json");
            foreach (var content in new[] { "broken", "{\"EditorFraction\":0.99}", "{\"NavigatorWidth\":0}" })
            {
                File.WriteAllText(path, content);
                if (content == "broken") Assert.Throws<JsonException>(() => new WorkbenchLayoutStore(root).Load());
                else Assert.Throws<IOException>(() => new WorkbenchLayoutStore(root).Load());
                Assert.Equal(content, File.ReadAllText(path));
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void InvalidSaveRetainsTheExistingLayout()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkdownLayout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var store = new WorkbenchLayoutStore(root);
            var expected = new MarkdownWorkbenchLayout();
            store.Save(expected);
            Assert.Throws<ArgumentException>(() => store.Save(expected with { EditorFraction = double.NaN }));
            Assert.Equal(expected, store.Load());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
