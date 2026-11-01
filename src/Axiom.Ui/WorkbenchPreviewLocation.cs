using System.Globalization;
using System.Text.Json;

namespace Axiom.Ui;

public static class WorkbenchPreviewLocation
{
    public static string ScrollToSource(string token, int sourceOffset)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceOffset);
        var encodedToken = JsonSerializer.Serialize(token);
        var offset = sourceOffset.ToString(CultureInfo.InvariantCulture);
        return $$"""
            (() => {
              if (document.documentElement.dataset.linkToken !== {{encodedToken}}) return false;
              const blocks = [...document.querySelectorAll('.source-block')];
              const target = {{offset}};
              let block = blocks[0];
              for (const candidate of blocks) { if (+candidate.dataset.sourceStart <= target) block = candidate; else break; }
              if (!block) return false;
              const first = +block.dataset.sourceStart, last = +block.dataset.sourceEnd;
              const fraction = Math.max(0, Math.min(1, (target - first) / Math.max(1, last - first)));
              if (window.__axiomReading) window.__axiomReading.ignoreUntil = performance.now() + 350;
              window.scrollTo(0, window.scrollY + block.getBoundingClientRect().top + fraction * block.offsetHeight - 12);
              return true;
            })()
            """;
    }
}
