using Axiom.Core;
using Axiom.Ui;

namespace Axiom.App;

internal static class CSharpFenceTokenBuilder
{
    internal static IReadOnlyList<WorkbenchCodeToken> Build(DocumentStructure structure)
    {
        var fences = structure.Nodes.Where(node => node.Kind == DocumentStructureNodeKind.Code)
                              .Select(node => new WorkbenchCodeFence(node.Source.Offset, node.Source.Length, node.Language));
        return WorkbenchCodeFenceTokens.Build(structure.SourceText, fences, CSharpSyntax.IsLanguage
                                           , source => CSharpSyntax.Tokenize(source).Select(token => new WorkbenchCodeToken(token.Offset, token.Length, token.Kind)).ToArray());
    }
}
