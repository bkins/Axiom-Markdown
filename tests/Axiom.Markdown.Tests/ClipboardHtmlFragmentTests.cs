using Axiom.Clipboard;
using System.Text;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class ClipboardHtmlFragmentTests
{
    [Fact]
    public void UsesByteOffsetsForUnicodeAndExcludesClipboardHeadersAndSurroundingHtml()
    {
        const string template = "Version:1.0\r\nStartFragment:{0:D10}\r\nEndFragment:{1:D10}\r\n";
        const string before = "<html><body><!--StartFragment-->";
        const string fragment = "<p>café 🎲</p>";
        const string after = "<!--EndFragment--></body></html>";
        var headerLength = Encoding.UTF8.GetByteCount(string.Format(template, 0, 0));
        var start = headerLength + Encoding.UTF8.GetByteCount(before);
        var end = start + Encoding.UTF8.GetByteCount(fragment);
        var payload = Encoding.UTF8.GetBytes(string.Format(template, start, end) + before + fragment + after + "\0");
        Assert.Equal(fragment, ClipboardHtmlFragment.Extract(payload));
    }

    [Fact]
    public void RejectsMalformedOffsetsAndInvalidUtf8()
    {
        Assert.Throws<IOException>(() => ClipboardHtmlFragment.Extract(Encoding.UTF8.GetBytes("Version:1.0\r\nStartFragment:999\r\nEndFragment:1000\r\n<p>x</p>")));
        Assert.Throws<IOException>(() => ClipboardHtmlFragment.Extract(Encoding.UTF8.GetBytes("Version:1.0\r\nStartFragment:0\r\nEndFragment:20\r\n<p>x</p>")));
        Assert.Throws<IOException>(() => ClipboardHtmlFragment.Extract(new byte[] { 0xff, 0xfe }));
    }
}
