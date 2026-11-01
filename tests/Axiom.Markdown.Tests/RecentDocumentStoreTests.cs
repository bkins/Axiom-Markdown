using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class RecentDocumentStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AxiomRecent-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void RecordingDeduplicatesAndRetainsOnlyTheMostRecentHundredWithoutOpeningFiles()
    {
        var store = new RecentDocumentStore(_root);
        Assert.Empty(store.Load());
        for (var index = 0; index < 102; index++) store.Record(Path.Combine(_root, index + ".md"));
        var first = Path.Combine(_root, "2.md");
        store.Record(first);
        var entries = store.Load();
        Assert.Equal(100, entries.Count);
        Assert.Equal(first, entries[0].Path);
        Assert.Single(entries, entry => entry.Path == first);
        Assert.DoesNotContain(entries, entry => entry.Path == Path.Combine(_root, "0.md"));
        Assert.False(File.Exists(first));
    }

    [Fact]
    public void RemoveAndClearChangeOnlyHistoryAndLeaveDocumentsAndDraftsIntact()
    {
        Directory.CreateDirectory(_root);
        var document = Path.Combine(_root, "Document.md");
        var draft = Path.Combine(_root, "draft.json");
        File.WriteAllText(document, "saved source");
        File.WriteAllText(draft, "unsaved draft");
        var store = new RecentDocumentStore(_root);
        store.Record(document);
        store.Record(Path.Combine(_root, "Missing.md"));
        store.Remove(document);
        Assert.Single(new RecentDocumentStore(_root).Load());
        store.Remove(null);
        Assert.Empty(new RecentDocumentStore(_root).Load());
        Assert.Equal("saved source", File.ReadAllText(document));
        Assert.Equal("unsaved draft", File.ReadAllText(draft));
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("{\"FormatVersion\":2}")]
    [InlineData("{\"Entries\":null}")]
    [InlineData("{\"Entries\":[{\"Path\":\"relative.md\"}]}")]
    public void InvalidHistoryIsPreservedWhenReadingOrRecordingFails(string source)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, "recent-documents.json");
        File.WriteAllText(path, source);
        var store = new RecentDocumentStore(_root);
        Assert.Throws<IOException>(() => store.Load());
        Assert.Throws<IOException>(() => store.Record(Path.Combine(_root, "New.md")));
        Assert.Equal(source, File.ReadAllText(path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }
}
