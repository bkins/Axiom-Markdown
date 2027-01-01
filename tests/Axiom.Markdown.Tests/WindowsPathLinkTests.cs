using Axiom.App;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class WindowsPathLinkTests
{
    [Theory]
    [InlineData("file:///C:/Project%20Files/", @"C:\Project Files\")]
    [InlineData("FILE:///D:/Reports/r%C3%A9sum%C3%A9%23final.pdf", @"D:\Reports\résumé#final.pdf")]
    [InlineData("file:///D:/Reports/note%2520.md", @"D:\Reports\note%20.md")]
    public void ResolvesDrivePaths(string destination, string expected)
    {
        if (!OperatingSystem.IsWindows()) return;

        Assert.Equal(expected, WindowsPathLink.ResolvePath(destination));
    }

    [Theory]
    [InlineData("file://server/share/report.pdf")]
    [InlineData("file:////server/share/report.pdf")]
    [InlineData("file:///C:/report.pdf:stream")]
    [InlineData("file:///C:/folder/%5Cname.pdf")]
    [InlineData("file:///C:/report.pdf#heading")]
    [InlineData("file:///C:/report.pdf?query")]
    [InlineData("file:///C:/report%00.pdf")]
    public void RejectsUnsupportedWindowsPaths(string destination)
    {
        Assert.Throws<IOException>(() => WindowsPathLink.ResolvePath(destination));
    }
}
