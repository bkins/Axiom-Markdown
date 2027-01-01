using Axiom.App;
using Axiom.Core;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class CSharpFenceTokenBuilderTests
{
    [Theory]
    [InlineData("```csharp\npublic class Example {}\n```\n")]
    [InlineData("~~~cs\r\npublic class Example {}\r\n~~~\r\n")]
    [InlineData("> ```c#\n> public class Example {}\n> ```\n")]
    [InlineData("- item\n\n  ```cs\n  public class Example {}\n  ```\n")]
    public void ActualMarkdownStructurePreservesTokenLocations(string source)
    {
        var structure = new MarkdownStructureService().Parse(source);
        var tokens = CSharpFenceTokenBuilder.Build(structure);
        Assert.Contains(tokens, token => token.Kind == "keyword" && source.Substring(token.Offset, token.Length) == "public");
    }
}
