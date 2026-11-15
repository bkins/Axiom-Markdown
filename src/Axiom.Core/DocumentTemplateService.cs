using Axiom.Templates;

namespace Axiom.Core;

public static class DocumentTemplateService
{
    public static string Expand(string template, string title, DateOnly date)
    {
        return PlainTemplateExpansion.Expand(template, title, date, source => DocumentIdCodec.Find(source) is not null);
    }
}
