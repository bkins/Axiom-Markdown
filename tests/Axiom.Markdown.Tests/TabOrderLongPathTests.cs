using System.Text;
using System.Text.Json;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class TabOrderLongPathTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "MarkdownLongOrder-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ValidSavedFileKeyLongerThan160CharactersRoundTripsWithoutOpeningItsPath()
    {
        var path = Path.Combine(_root, new string('a', 90), new string('b', 80) + ".md");
        var key = "file:" + path.ToUpperInvariant();
        Assert.True(key.Length > 160);
        var store = new TabOrderStore(_root);
        store.Save(new TabOrderSnapshot { Entries = [new(key, path)] });
        Assert.Equal(key, Assert.Single(store.Load().Entries).DraftKey);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void BoundedMaximumPathDerivedKeyRemainsSupported()
    {
        var key = new string('k', 32772);
        var store = new TabOrderStore(_root);
        store.Save(new TabOrderSnapshot { Entries = [new(key, Path.Combine(_root, "saved.md"))] });
        Assert.Equal(key, Assert.Single(store.Load().Entries).DraftKey);
    }

    [Fact]
    public void OversizedSerializedSavePreservesThePreviousLoadableSnapshot()
    {
        var store = new TabOrderStore(_root);
        store.Save(new TabOrderSnapshot { Entries = [new("original", null)] });
        var path = Path.Combine(_root, "tab-order.json");
        var before = File.ReadAllBytes(path);
        var longDirectory = Path.Combine(_root, string.Join(Path.DirectorySeparatorChar, Enumerable.Repeat(new string('a', 120), 10)));
        var oversized = new TabOrderSnapshot
        {
            Entries = Enumerable.Range(0, 1024).Select(index => new TabOrderEntry("entry-" + index, Path.Combine(longDirectory, index + ".md"))).ToList()
        };
        Assert.True(Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(oversized)) > 1048576);
        Assert.Throws<IOException>(() => store.Save(oversized));
        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Equal("original", Assert.Single(store.Load().Entries).DraftKey);
        Assert.Empty(Directory.GetFiles(_root, "*.tmp"));
    }

    [Fact]
    public void KeyBeyondSupportedPathDerivedBoundIsRejectedWithoutReplacement()
    {
        var store = new TabOrderStore(_root);
        store.Save(new TabOrderSnapshot { Entries = [new("original", null)] });
        var path = Path.Combine(_root, "tab-order.json");
        var before = File.ReadAllBytes(path);
        Assert.Throws<IOException>(() => store.Save(new TabOrderSnapshot { Entries = [new(new string('k', 32773), null)] }));
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    public void Dispose()
    {
        var fullRoot = Path.GetFullPath(_root);
        if (!fullRoot.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(fullRoot).StartsWith("MarkdownLongOrder-", StringComparison.Ordinal)) throw new IOException("Refusing cleanup outside the owned tab-order fixture.");
        if (Directory.Exists(fullRoot)) Directory.Delete(fullRoot, recursive: true);
    }
}
