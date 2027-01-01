using System.Text.Json;

namespace Axiom.Ui;

public static class WorkbenchPreviewScrollScript
{
    public static string ReadUserScroll(string token)
    {
        var encodedToken = JsonSerializer.Serialize(token);
        return $$"""
            (() => {
              if (document.documentElement.dataset.linkToken !== {{encodedToken}}) return null;
              if (!window.__axiomReading) {
                const state = window.__axiomReading = { counter: 0, ignoreUntil: 0, inputUntil: 0 };
                for (const name of ['wheel','touchstart','pointerdown','keydown'])
                  window.addEventListener(name, () => { state.inputUntil = performance.now() + 1200; state.ignoreUntil = 0; }, { passive: true });
                window.addEventListener('scroll', () => {
                  if (performance.now() > state.ignoreUntil && performance.now() < state.inputUntil) state.counter++;
                }, { passive: true });
              }
              const blocks = [...document.querySelectorAll('.source-block')];
              let block = blocks[0];
              for (const candidate of blocks) { if (candidate.getBoundingClientRect().top <= 18) block = candidate; else break; }
              if (!block) return null;
              const fraction = Math.max(0, Math.min(1, (12 - block.getBoundingClientRect().top) / Math.max(1, block.offsetHeight)));
              return { counter: window.__axiomReading.counter, offset: Math.round(+block.dataset.sourceStart + fraction * (+block.dataset.sourceEnd - +block.dataset.sourceStart)) };
            })()
            """;
    }
}
