using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class TabOrderStoreTests
{
    [Fact]
    public void RoundTripRetainsDraftIdentityAndOrderWithoutReadingOrOpeningTheSavedPaths()
    {
        var root = Path.Combine(Path.GetTempPath(), "AxiomTabOrder-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(root, "missing.md");
            var store = new TabOrderStore(root);
            store.Save(new TabOrderSnapshot
                       {
                           Entries = [new("second", path), new("first", null)]
                       });
            Assert.Equal(new[] { "second", "first" }, store.Load().Entries.Select(entry => entry.DraftKey));
            Assert.False(File.Exists(path));
            store.Save(new TabOrderSnapshot { Entries = [new("first", null), new("second", path)] });
            Assert.Equal("first", store.Load().Entries[0].DraftKey);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("{\"FormatVersion\":2}")]
    [InlineData("{\"Entries\":null}")]
    [InlineData("{\"Entries\":[{\"DraftKey\":\"same\"},{\"DraftKey\":\"same\"}]}")]
    [InlineData("{\"Entries\":[{\"DraftKey\":\"one\",\"Path\":\"relative.md\"}]}")]
    public void InvalidOrderIsRejectedWithoutRewritingItsFile(string source)
    {
        var root = Path.Combine(Path.GetTempPath(), "AxiomTabOrder-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "tab-order.json");
            File.WriteAllText(path, source);
            Assert.Throws<IOException>(() => new TabOrderStore(root).Load());
            Assert.Equal(source, File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
