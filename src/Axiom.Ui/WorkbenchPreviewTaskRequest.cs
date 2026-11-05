using System.Globalization;

namespace Axiom.Ui;

public static class WorkbenchPreviewTaskRequest
{
    public static bool TryParse(Uri request, string? expectedToken, out int offset, out bool wasChecked)
    {
        offset = 0;
        wasChecked = false;
        if (!request.IsAbsoluteUri || request.Scheme != "axiom-task" || request.Host != "toggle"
            || !string.IsNullOrEmpty(request.Query) || !string.IsNullOrEmpty(request.Fragment) || string.IsNullOrEmpty(expectedToken)) return false;
        var parts = request.AbsolutePath.Trim('/').Split('/');
        if (parts.Length != 3 || parts[0] != expectedToken || parts[2] is not ("0" or "1")
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out offset)) return false;
        wasChecked = parts[2] == "1";
        return true;
    }
}
