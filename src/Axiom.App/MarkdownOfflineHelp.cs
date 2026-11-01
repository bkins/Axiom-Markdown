using System.Reflection;

namespace Axiom.App;

internal static class MarkdownOfflineHelp
{
    internal static string Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Axiom.Markdown.Help.UserGuide.md")
            ?? throw new IOException("The bundled Markdown User Guide is unavailable.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
