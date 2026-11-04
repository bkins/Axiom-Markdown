using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchCodeFenceTokensTests
{
    [Fact]
    public void SelectsSupportedFenceBodiesAndKeepsSourceOffsetsAcrossLineEndings()
    {
        const string source = "# intro\r\n```cs\r\npublic class C {}\r\n```\r\n\n~~~python\npublic\n~~~\n\n~~~csharp\npublic class D {}";
        var first = source.IndexOf("```cs", StringComparison.Ordinal);
        var other = source.IndexOf("~~~python", StringComparison.Ordinal);
        var last = source.IndexOf("~~~csharp", StringComparison.Ordinal);
        WorkbenchCodeFence[] fences = [new(first, other - first, "cs")
                                    , new(other, last - other, "python")
                                    , new(last, source.Length - last, "csharp")];
        var tokens = WorkbenchCodeFenceTokens.Build(source, fences, language => language is "cs" or "csharp", TokenizePublic);
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.Equal("public", source.Substring(token.Offset, token.Length)));
        Assert.True(tokens[0].Offset < other && tokens[1].Offset > last);
    }

    [Fact]
    public void RejectsInvalidFenceRangesAndOutOfRangeTokenizerResults()
    {
        const string source = "```cs\npublic\n```";
        var tokens = WorkbenchCodeFenceTokens.Build(source, [new(-1, 4, "cs"), new(0, source.Length, "cs")], _ => true
            , body => [new(-1, 2, "keyword"), new(0, body.Length + 1, "keyword"), new(0, 6, "keyword")]);
        var valid = Assert.Single(tokens);
        Assert.Equal("public", source.Substring(valid.Offset, valid.Length));
    }

    private static IReadOnlyList<WorkbenchCodeToken> TokenizePublic(string body)
    {
        var offset = body.IndexOf("public", StringComparison.Ordinal);
        return offset < 0 ? [] : [new(offset, 6, "keyword")];
    }
}
