using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class ShellPreferencesTests
{
    [Theory]
    [InlineData("{\"ToolbarCommands\":null}")]
    [InlineData("{\"FontSize\":7}")]
    [InlineData("{\"FontSize\":41}")]
    [InlineData("{\"TabWidth\":0}")]
    [InlineData("{\"TabWidth\":9}")]
    [InlineData("{\"ToolbarCommands\":\"document.save,document.save\"}")]
    [InlineData("{\"ToolbarCommands\":\"document.save,,document.new\"}")]
    public void InvalidToolbarPreferencesAreRejectedWithoutRewritingTheFile(string source)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "editor.json");
            File.WriteAllText(path, source);
            Assert.Throws<IOException>(() => new EditorPreferencesStore(root).Load());
            Assert.Equal(source, File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void ExistingPreferencesGainOriginalAxiomShellDefaults()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Assert.True(new MarkdownPreferences().HighlightCurrentLine);
            Assert.False(new MarkdownPreferences().ShowNonPrintingCharacters);
            Assert.Equal(4, new MarkdownPreferences().TabWidth);
            File.WriteAllText(Path.Combine(root
                                         , "editor.json")
                            , "{\"Appearance\":1,\"WordWrap\":false,\"FontSize\":17}");
            var preferences = new EditorPreferencesStore(root).Load();
            Assert.True(preferences.CompactTitleBar);
            Assert.True(preferences.ShowFileNavigator);
            Assert.False(preferences.ShowOutline);
            Assert.Equal(MenuStyle.Quiet, preferences.MenuStyle);
            Assert.False(preferences.WordWrap);
            Assert.Equal(17, preferences.FontSize);
            Assert.Equal(MarkdownPreferences.DefaultToolbarCommands, preferences.ToolbarCommands);
            Assert.False(preferences.ToolbarOnSide);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void ShellChoicesPersistAndMalformedMenuStyleIsRejected()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var store = new EditorPreferencesStore(root);
            var preferences = new MarkdownPreferences
                              {
                                  CompactTitleBar   = false
                                , MenuStyle         = MenuStyle.Rounded
                                , ShowFileNavigator = false
                                , ShowOutline       = true
                                , ToolbarCommands   = "document.save,document.new"
                                , ToolbarOnSide     = true
                              };
            store.Save(preferences);
            Assert.Equal(preferences, store.Load());
            File.WriteAllText(Path.Combine(root, "editor.json"), "{\"MenuStyle\":999}");
            Assert.Throws<IOException>(() => store.Load());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData(8, 1)]
    [InlineData(40, 8)]
    public void EditorOptionsRoundTripAtSharedBounds(int fontSize, int tabWidth)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var store = new EditorPreferencesStore(root);
            var preferences = new MarkdownPreferences
                              {
                                  FontSize                  = fontSize
                                , TabWidth                  = tabWidth
                                , HighlightCurrentLine      = false
                                , ShowNonPrintingCharacters = true
                              };
            store.Save(preferences);
            Assert.Equal(preferences, store.Load());
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
