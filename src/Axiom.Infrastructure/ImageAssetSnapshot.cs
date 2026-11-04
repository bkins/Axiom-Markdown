namespace Axiom.Infrastructure;

public sealed class ImageAssetSnapshot
{
    internal ImageAssetSnapshot(string referenceId
                              , string dataUri
                              , string suggestedAltText
                              , int    byteCount)
    {
        ReferenceId      = referenceId;
        DataUri          = dataUri;
        SuggestedAltText = suggestedAltText;
        ByteCount        = byteCount;
    }

    public string ReferenceId { get; }
    public string DataUri { get; }
    public string SuggestedAltText { get; }
    public int ByteCount { get; }
}
