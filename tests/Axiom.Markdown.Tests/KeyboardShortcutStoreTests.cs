using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class KeyboardShortcutStoreTests
{
    [Fact]
    public void RoundTripRetainsDisabledBindingsAndLeavesEditorPreferencesAlone()
    {
        var root = CreateRoot();
        try
        {
            var editorPath = Path.Combine(root, "editor.json");
            File.WriteAllText(editorPath, "retained editor preferences");
            var store = new KeyboardShortcutStore(root);
            Assert.Empty(store.Load().Overrides);
            store.Save(new KeyboardShortcutPreferences
                       {
                           Overrides = new()
                                       {
                                           ["document.new"]  = "Ctrl+J"
                                         , ["document.save"] = null
                                       }
                       });
            var loaded = store.Load();
            Assert.Equal("Ctrl+J", loaded.Overrides["document.new"]);
            Assert.Null(loaded.Overrides["document.save"]);
            store.Save(new KeyboardShortcutPreferences());
            Assert.Empty(store.Load().Overrides);
            Assert.Equal("retained editor preferences", File.ReadAllText(editorPath));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("{\"FormatVersion\":2}")]
    [InlineData("{\"Overrides\":null}")]
    [InlineData("not JSON")]
    public void InvalidSavedSettingsAreReportedWithoutRewriting(string source)
    {
        var root = CreateRoot();
        try
        {
            var path = Path.Combine(root, "shortcuts.json");
            File.WriteAllText(path, source);
            Assert.Throws<IOException>(() => new KeyboardShortcutStore(root).Load());
            Assert.Equal(source, File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void FailedReplacementRetainsExistingPathAndRemovesItsTemporaryFile()
    {
        var root = CreateRoot();
        try
        {
            var target = Path.Combine(root, "shortcuts.json");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "retained.txt"), "retained");
            var failure = Record.Exception(() => new KeyboardShortcutStore(root).Save(new()));
            Assert.True(failure is IOException or UnauthorizedAccessException, failure?.ToString());
            Assert.Equal("retained", File.ReadAllText(Path.Combine(target, "retained.txt")));
            Assert.Empty(Directory.GetFiles(root, "*.tmp"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AxiomShortcuts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
