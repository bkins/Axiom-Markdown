using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class WorkspacePinStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AxiomWorkspacePinTests", Guid.NewGuid().ToString("N"));
    private readonly string _stateRoot;

    public WorkspacePinStoreTests()
    {
        _stateRoot = Path.Combine(_root, "state");
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        var parent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "AxiomWorkspacePinTests")) + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(_root).StartsWith(parent, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Refusing cleanup outside the workspace pin test root.");
        }

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    [Fact]
    public async Task PinsPersistPerWorkspaceAndCanBeRemoved()
    {
        var firstWorkspace = Path.Combine(_root, "first");
        var secondWorkspace = Path.Combine(_root, "second");
        Directory.CreateDirectory(firstWorkspace);
        Directory.CreateDirectory(secondWorkspace);
        var document = Path.Combine(firstWorkspace, "notes", "pinned.md");
        Directory.CreateDirectory(Path.GetDirectoryName(document)!);
        await File.WriteAllTextAsync(document, "# Pinned\n");

        var paths = new AppDataPaths(_stateRoot);
        var firstStore = new WorkspacePinStore(paths);
        await firstStore.InitializeAsync();
        var service = new WorkspacePinService(firstStore);
        await service.PinAsync(firstWorkspace, document);

        var reopenedStore = new WorkspacePinStore(paths);
        await reopenedStore.InitializeAsync();
        var reopenedService = new WorkspacePinService(reopenedStore);

        Assert.Equal(Path.Combine("notes", "pinned.md"), Assert.Single(await reopenedService.GetPinsAsync(firstWorkspace)).RelativePath);
        Assert.Empty(await reopenedService.GetPinsAsync(secondWorkspace));

        await reopenedService.UnpinAsync(firstWorkspace, document);

        Assert.Empty(await firstStore.GetPinsAsync(firstWorkspace));
    }

    [Theory]
    [InlineData("outside.md")]
    [InlineData("inside.txt")]
    public async Task PinningRejectsPathsOutsideWorkspaceAndNonMarkdown(string relativePath)
    {
        var workspace = Path.Combine(_root, "workspace");
        Directory.CreateDirectory(workspace);
        var store = new WorkspacePinStore(new AppDataPaths(_stateRoot));
        await store.InitializeAsync();
        var service = new WorkspacePinService(store);
        var path = relativePath == "outside.md"
            ? Path.Combine(_root, relativePath)
            : Path.Combine(workspace, relativePath);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.PinAsync(workspace, path));
    }
}
