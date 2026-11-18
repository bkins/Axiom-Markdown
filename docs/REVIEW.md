# Axiom Markdown 0.3.0 review

Status: local unsigned review candidate for the approved capability-driven shared UI. The frozen **0.2.1+9432d162414b** candidate remains unchanged; its outline crash is documented in [the retained checklist](REVIEW-0.2.1.md). Exact 0.3.0 source and package evidence is recorded in [the delivery record](DELIVERY-0.3.0.md). This checklist does not imply candidate, Security, release or organizational acceptance.

## Automation evidence

- [x] The 98-row edition inventory is implemented for its reviewed Full/Markdown assignments; the Markdown-only walkthrough and diagnostics implementations are documented in the linked shared UI checkpoint.
- [x] Full consumer suite: 590/590 passed. Markdown consumer suite: 440/440 passed. Both load Axiom.Ui 0.52.0+0241f662b8b5 with matching SHA-256 `C87B06C0AC16F7DE196DEF7F1342ED9A161D6876479394BDAACEBD40E9589C6C`.
- [x] Focused shared outline tests: 4/4 passed, including a recycled null outline item.
- [x] Exact packaged native probes: Help/diagnostics 16/16, outline 11/11 (including selecting “Other item” with exact caret offset and editor focus), and file actions 16/16 (including Save caret/selection/Undo retention).
- [x] Coding standards audit: 571 maintained files checked, no findings.
- [x] The exact package manifest covers 275 payload files; all 275 SHA-256 values still match after the native probes. Exact-package results are in [the delivery record](DELIVERY-0.3.0.md).

Automated checks do not replace the human review below. The 0.2.1 crash occurred in the old item-template lambda while Avalonia recycled a virtualized row; “Other item” was the selected heading, not evidence that the document text was malformed.

## Human review

- [ ] Launch the exact `payload/Start-Axiom-Markdown.cmd` candidate and confirm it uses a separate review state. Compare the compact title/command bar, tabs, navigator, outline and status layout with original Axiom.
- [ ] Select “Other item” and other outline headings repeatedly while scrolling and changing documents. Confirm no crash and that caret/focus moves to the selected heading. Try document structure browsing, links and task/code nodes.
- [ ] Try hamburger/menu mouse and keyboard access, editor/file/folder context menus, shortcuts, command palette, tab navigation, search, split/focused/reading views, pane resizing, themes and toolbar customization.
- [ ] Edit and explicitly Save a disposable document; check caret, selection and Undo, then exercise recovery and an external-change conflict without overwriting another version.
- [ ] Review offline Help and the Guided walkthrough. Open Diagnostics and local data and confirm it shows only app/runtime/path/file metadata, not document, log, credential or database contents.
- [ ] Open representative Markdown and inspect preview sanitation notices, remote-image defaults, external-link confirmation, local images/Mermaid, imports and exports. Confirm source is unchanged until explicit editing/saving.
- [ ] In a disposable workspace, review file/folder selection, move/cancel/dirty-document safeguards, empty-folder destinations, batch actions, Copy/Paste and Recycle behavior. Relative links are not rewritten.
- [ ] In a disposable repository, review Git and terminal controls and the effective organization policy. Terminal policy is an application gate, not an OS sandbox.
- [ ] Review keyboard order, screen-reader names, contrast, themes and relevant 100/150/200% DPI settings on the exact candidate.
- [ ] Exercise real Windows clipboard bitmap and image-file formats, including cancellation and safe asset creation; these OS clipboard formats remain unverified under ENH-329.
- [ ] Have Security review the source, architecture, retained/excluded features, dependencies/notices, local plaintext drafts/cache, network/process behavior and fixed machine-policy controls. Record any required restrictions.
- [ ] Before team distribution, complete the organization's installer/signing/update-feed review and real installed-update checks. Record approved source/package hashes and restrictions.

Full Axiom's workspace knowledge catalog, Full-style state maintenance and registration remain edition-specific and are not added to Markdown. Do not infer acceptance from the test results, local candidate, source availability or silence. Full Axiom's prior candidates and CP/PDF/OCR holds remain separate.
