using Xunit;

namespace Axiom.Templates.Tests;

public sealed class PlainTemplateReaderTests
{
    [Fact]
    public async Task ReadsMarkdownWithoutChangingTheSource()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".md");
        const string source = "# {{title}}\r\n{{date}}";
        await File.WriteAllTextAsync(path, source);
        try
        {
            Assert.Equal(source, await PlainTemplateReader.ReadAsync(path));
            Assert.Equal(source, await File.ReadAllTextAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task RejectsUnsupportedExtensionsAndOversizeTemplates()
    {
        var unsupported = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".txt");
        var oversized = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".md");
        await File.WriteAllTextAsync(unsupported, "text");
        await using (var stream = new FileStream(oversized, FileMode.CreateNew, FileAccess.Write))
            stream.SetLength(PlainTemplateReader.MaximumTemplateBytes + 1L);
        try
        {
            await Assert.ThrowsAsync<ArgumentException>(() => PlainTemplateReader.ReadAsync(unsupported));
            await Assert.ThrowsAsync<IOException>(() => PlainTemplateReader.ReadAsync(oversized));
        }
        finally
        {
            File.Delete(unsupported);
            File.Delete(oversized);
        }
    }
}
