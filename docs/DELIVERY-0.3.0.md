# Axiom Markdown 0.3.0 review delivery — November 17, 2026

Exact local review candidate: **0.3.0+967dc97ebae3**, unsigned Windows x64. Source commit: **967dc97ebae3b2276927595999d479cd9de2e9f5** on local branch `benny/shared-ui-foundation`. The commit and candidate have not been pushed or published.

Local candidate folder: [Axiom-Markdown-0.3.0-967dc97ebae3-win-x64](../artifacts/Axiom-Markdown-0.3.0-967dc97ebae3-win-x64). Launch `payload/Start-Axiom-Markdown.cmd`; it uses isolated state `AxiomMarkdown-Review-0.3.0-967dc97ebae3`. This is a portable candidate only; no installer, release feed, Windows registration or Full Axiom opener change was made.

## Shared UI and fixes

Both editions now reference Axiom.Ui **0.52.0+0241f662b8b5**, with identical shared-assembly SHA-256 `C87B06C0AC16F7DE196DEF7F1342ED9A161D6876479394BDAACEBD40E9589C6C`. The 98-row approved matrix has source evidence for all 98 reviewed assignments. Markdown contributes its offline Guided walkthrough and host-owned, read-only diagnostics; the shared Help and details controls appear only when the host supplies the capability.

The reported 0.2.1 crash occurred in the old outline template while Avalonia recycled a virtualized row. The heading “Other item” was the selected row; evidence does not indicate damaged document text. The later shared template checks a recycled item for null before reading its label. The exact 0.3.0 package passed the structure probe 11/11, including selecting “Other item” and checking exact caret and focus. The Save caret/selection/Undo repair is also verified in the exact package.

## Verification

- Markdown Release solution: 440/440 tests passed. Full Axiom consumer suite: 590/590 passed.
- Coding standards audit: 571 maintained files, no findings.
- Exact package Help/diagnostics probe: 16/16; outline probe: 11/11; file-action probe: 16/16.
- Payload manifest covers 275 files; all 275 hashes matched after the probes. Payload size is 239,261,772 bytes.
- Executable SHA-256: `E7F868FCD3E49965A10B4B9BDBF8597D469B4A7C220A7E45330680D6E6DB0AFE`.
- Launcher SHA-256: `9A5A3148FD15429DD432E4B8AF2E526C04E587F5A9DD3C3217969C6A55DC08EA`.

Native results: [outline](../artifacts/Axiom-Markdown-0.3.0-967dc97ebae3-win-x64/checks/native-structure-result-0.3.0.json), [Help/diagnostics](../artifacts/Axiom-Markdown-0.3.0-967dc97ebae3-win-x64/checks/native-help-result-0.3.0.json), [Save/file actions](../artifacts/Axiom-Markdown-0.3.0-967dc97ebae3-win-x64/checks/native-file-actions-result-0.3.0.json), and [payload validation](../artifacts/Axiom-Markdown-0.3.0-967dc97ebae3-win-x64/checks/payload-validation-0.3.0.json).

## Human review remains open

Ben's exact-candidate visual/UAT review, real Windows clipboard bitmap/image-file formats (ENH-329), accessibility/screen-reader/contrast/DPI review, Security review and organizational installer/signing/update approval remain pending. Use the current [0.3.0 checklist](REVIEW.md). The frozen [0.2.1 delivery record](DELIVERY-0.2.1.md) and candidate remain retained and unaccepted.
