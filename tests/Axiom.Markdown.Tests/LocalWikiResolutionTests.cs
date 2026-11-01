using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class LocalWikiResolutionTests
{
    [Fact]
    public void NamesHeadingsIdentityAndExplicitPathsRemainLocalAndAmbiguityIsDisclosed()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "MarkdownWiki"));
        var first = Path.Combine(root, "One", "Target.md");
        var second = Path.Combine(root, "Two", "Target.md");
        var identity = Guid.NewGuid();
        var parser = new MarkdownStructureService();
        var documents = new Dictionary<string, DocumentStructure>
                        {
                            [first]  = parser.Parse(DocumentIdCodec.Enroll("# Unique title\n\n## Live heading\n", identity))
                          , [second] = parser.Parse("# Other title\n\n## Repeated\n\n## Repeated\n")
                        };
        var resolver = new WikiLinkResolver(root, documents);
        var ambiguous = resolver.Resolve(first, Link("Target"));
        Assert.Equal(MarkdownLinkResolutionStatus.Ambiguous, ambiguous.Status);
        Assert.Equal(2, ambiguous.Candidates.Count);
        Assert.Null(ambiguous.TargetPath);
        var heading = resolver.Resolve(first, Link("Unique title#Live heading"));
        Assert.Equal(MarkdownLinkResolutionStatus.Resolved, heading.Status);
        Assert.Equal("live-heading", heading.Fragment);
        Assert.Equal(documents[first].Headings[1].Source, heading.Source);
        Assert.Equal(first, resolver.Resolve(first, Link("id:" + identity)).TargetPath);
        Assert.Equal(second, resolver.Resolve(first, Link("Two/Target.md")).TargetPath);
        Assert.Equal(MarkdownLinkResolutionStatus.Ambiguous, resolver.Resolve(first, Link("Two/Target.md#Repeated")).Status);
        Assert.Equal(MarkdownLinkResolutionStatus.MissingHeading, resolver.Resolve(first, Link("Unique title#missing")).Status);
        Assert.Equal(MarkdownLinkResolutionStatus.MissingDocument, resolver.Resolve(first, Link("missing")).Status);
        Assert.Equal(MarkdownLinkResolutionStatus.InvalidPath, resolver.Resolve(first, Link("../escape.md")).Status);
        Assert.Equal(MarkdownLinkResolutionStatus.InvalidPath, resolver.Resolve(first, Link("https://example.com")).Status);
        Assert.Equal(MarkdownLinkResolutionStatus.Unverified, new WikiLinkResolver(root, documents, complete: false).Resolve(first, Link("Unique title")).Status);
        Assert.Equal(first, new WikiLinkResolver(root, documents, complete: false).Resolve(first, Link("One/Target.md")).TargetPath);
    }

    [Fact]
    public async Task LocalCatalogUsesDirtyTitlesAndHeadingsWithoutWritingFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkdownWiki-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "Target.md");
            const string saved = "# Saved title\n\n## Saved heading\n";
            await File.WriteAllTextAsync(path, saved);
            var files = new FileDocumentStore();
            var live = new MarkdownStructureService().Parse("# Unsaved title\n\n## Unsaved heading\n");
            var catalog = await new WorkspaceWikiLinkService(files, new MarkdownLinkTargetReader(files)).BuildAsync(root, _ => live);
            var result = catalog.Resolve(path, Link("Unsaved title#Unsaved heading"));
            Assert.Equal(MarkdownLinkResolutionStatus.Resolved, result.Status);
            Assert.Equal(live.Headings[1].Source, result.Source);
            Assert.Equal(saved, await File.ReadAllTextAsync(path));
            var missing = await new MarkdownLinkTargetReader(files).ReadAsync(root, Path.Combine(root, "missing.md"));
            Assert.Equal(MarkdownLinkResolutionStatus.MissingDocument, missing.Status);
            var outside = await new MarkdownLinkTargetReader(files).ReadAsync(root, Path.Combine(Path.GetTempPath(), "outside.md"));
            Assert.Equal(MarkdownLinkResolutionStatus.Unavailable, outside.Status);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static string Link(string value) => WikiLinkResolver.Prefix + Uri.EscapeDataString(value);
}
