using System.Text.Json;

namespace Axiom.Ui;

public sealed record WorkbenchPreviewScrollSnapshot(int UserCounter, int SourceOffset)
{
    public static WorkbenchPreviewScrollSnapshot? Parse(string? value)
    {
        try
        {
            for (var attempt = 0; attempt < 3 && !string.IsNullOrWhiteSpace(value); attempt++)
            {
                using var document = JsonDocument.Parse(value);
                var root = document.RootElement;
                if (root.ValueKind == JsonValueKind.String)
                {
                    value = root.GetString();
                    continue;
                }
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("counter", out var counter)
                    || !root.TryGetProperty("offset", out var offset) || counter.ValueKind != JsonValueKind.Number
                    || offset.ValueKind != JsonValueKind.Number || !counter.TryGetInt32(out var userCounter)
                    || !offset.TryGetInt32(out var sourceOffset) || userCounter < 0 || sourceOffset < 0) return null;
                return new(userCounter, sourceOffset);
            }
        }
        catch (JsonException)
        {
        }
        return null;
    }
}
