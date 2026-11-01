namespace Axiom.Core;

public sealed record MarkdownWorkbenchLayout(double NavigatorWidth = 280
                                           , double OutlineWidth = 250
                                           , double SearchWidth = 320
                                           , double HelpWidth = 340
                                           , double EditorFraction = 0.5
                                           , bool   SearchVisible = false)
{
    public bool IsValid
    {
        get
        {
            return double.IsFinite(NavigatorWidth) && NavigatorWidth is >= 180 and <= 480
                && double.IsFinite(OutlineWidth) && OutlineWidth is >= 200 and <= 480
                && double.IsFinite(SearchWidth) && SearchWidth is >= 260 and <= 480
                && double.IsFinite(HelpWidth) && HelpWidth is >= 280 and <= 10000
                && double.IsFinite(EditorFraction) && EditorFraction is >= 0.15 and <= 0.85;
        }
    }
}
