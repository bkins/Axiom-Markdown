using System.Diagnostics;
using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class MarkdownLinkReaderBoundaryTests
{
    [Fact]
    public async Task LinkedFolderAndMissingChildrenAreRejectedBeforeOpenBufferOverlays()
    {
        if (!OperatingSystem.IsWindows()) return;
        var root = Path.Combine(Path.GetTempPath(), "MarkdownLinkBoundary-" + Guid.NewGuid().ToString("N"));
        var outside = Path.Combine(Path.GetTempPath(), "MarkdownLinkOutside-" + Guid.NewGuid().ToString("N"));
        var junction = Path.Combine(root, "linked");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(outside, "Target.md"), "# Outside");
            using var process = Process.Start(new ProcessStartInfo("cmd.exe")
            {
                Arguments             = $"/c mklink /J \"{junction}\" \"{outside}\""
              , CreateNoWindow         = true
              , UseShellExecute        = false
              , RedirectStandardOutput = true
              , RedirectStandardError  = true
            })!;
            await process.WaitForExitAsync();
            Assert.Equal(0, process.ExitCode);
            var reader = new MarkdownLinkTargetReader(new FileDocumentStore());
            Assert.Equal(MarkdownLinkResolutionStatus.ExcludedPath, (await reader.ReadAsync(root, Path.Combine(junction, "Target.md"))).Status);
            Assert.Equal(MarkdownLinkResolutionStatus.ExcludedPath, (await reader.ReadAsync(root, Path.Combine(junction, "missing.md"))).Status);
            var overlay = new MarkdownStructureService().Parse("# Dirty buffer");
            var resolved = await new MarkdownLinkResolver(reader).ResolveAsync(root, Path.Combine(root, "Source.md"), "linked/Target.md#dirty-buffer", _ => overlay);
            Assert.Equal(MarkdownLinkResolutionStatus.ExcludedPath, resolved.Status);
            Assert.Equal("# Outside", await File.ReadAllTextAsync(Path.Combine(outside, "Target.md")));
        }
        finally
        {
            if (Directory.Exists(junction)) Directory.Delete(junction);
            Directory.Delete(root, true);
            Directory.Delete(outside, true);
        }
    }
}
