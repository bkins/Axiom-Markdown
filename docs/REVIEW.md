# Axiom Markdown 0.3.3 review

Status: separate local unsigned file-action visibility follow-up to AXIOM-IN-064 and ENH-342. The exact candidate identity is in its generated package manifest and root review packet. The retained 0.3.2, [0.3.1](REVIEW-0.3.1.md), 0.3.0 and 0.2.1 candidates remain unchanged and separately unaccepted. This checklist does not imply candidate, Security, release or organizational acceptance.

## Automation evidence

- [x] The prior 0.3.0 baseline records source evidence for all 98 reviewed Full/Markdown assignments, plus the Markdown-only walkthrough and diagnostics. Its delivery record remains in the frozen 0.3.0 candidate.
- [x] Markdown Release solution passed 442/442 serially and the coding standards audit checked 574 maintained files with zero findings; Axiom.Ui 0.52.0 remains unchanged.
- [x] Source native UI follow-up passed 15/15 and file actions passed 19/19, including toggle absent without a workspace and restored after one opens. Packaged probes are recorded separately in the candidate packet.
- [ ] Exact 0.3.3 package manifest, native probe outputs and SHA-256 verification are recorded in [the delivery record](DELIVERY-0.3.3.md) and candidate packet after packaging.

Automated checks do not replace the human review below. The 0.2.1 crash occurred in the old item-template lambda while Avalonia recycled a virtualized row; “Other item” was the selected heading, not evidence that the document text was malformed.

## Human review

Complete the [AXIOM-IN-064 UI checklist](REVIEW-UI-FOLLOW-UP.md) on this exact candidate in addition to the cumulative checks below. The broad screenshot probe has a baseline failure separately tracked as ENH-345; it does not substitute for visual review.

- [ ] Launch the exact `payload/Start-Axiom-Markdown.cmd` candidate and confirm it uses a separate review state. Compare the compact title/command bar, tabs, navigator, outline and status layout with original Axiom.
- [ ] Open View and inspect the six submenus: Layout and focus, Navigation, Panels, Reading and preview, Editor, and Appearance and controls. Confirm the commands are easy to find and backed controls remain available as expected.
- [ ] Select “Other item” and other outline headings repeatedly while scrolling and changing documents. Confirm no crash and that caret/focus moves to the selected heading. Try document structure browsing, links and task/code nodes.
- [ ] Try hamburger/menu mouse and keyboard access, editor/file/folder context menus, shortcuts, command palette, tab navigation, search, split/focused/reading views, pane resizing, themes and toolbar customization.
- [ ] Single-click and double-click a Markdown filename in Workspace Files. Confirm both open the document without changing outline expansion; use the disclosure arrow to expand/collapse.
- [ ] Edit and explicitly Save a disposable document; check caret, selection and Undo, then press Ctrl+S again. Confirm the tab keeps the original filename and the second save does not open Save As. Exercise recovery and an external-change conflict without overwriting another version.
- [ ] Review offline Help and the Guided walkthrough. Open Diagnostics and local data and confirm it shows only app/runtime/path/file metadata, not document, log, credential or database contents.
- [ ] Open representative Markdown and inspect preview sanitation notices, remote-image defaults, external-link confirmation, local images/Mermaid, imports and exports. Confirm source is unchanged until explicit editing/saving.
- [ ] In a disposable workspace, review file/folder selection, move/cancel/dirty-document safeguards, empty-folder destinations, batch actions, Copy/Paste and Recycle behavior. Relative links are not rewritten.
- [ ] Confirm immediate actions such as Paste clipboard image, Paste image and Search folder contents have no dialog ellipsis; controls that open a picker or window retain one.
- [ ] In a disposable repository, review Git and terminal controls and the effective organization policy. Terminal policy is an application gate, not an OS sandbox.
- [ ] Review keyboard order, screen-reader names, contrast, themes and relevant 100/150/200% DPI settings on the exact candidate.
- [ ] Use Ctrl+V with a real Windows screenshot/bitmap and with plain text. Confirm images enter the recoverable draft, text keeps normal paste behavior, and explicit Save creates a companion asset and relative Markdown reference. Exercise actual Windows bitmap and image-file formats, including cancellation and safe asset creation; OS clipboard formats remain a human check under ENH-329.
- [ ] Have Security review the source, architecture, retained/excluded features, dependencies/notices, local plaintext drafts/cache, network/process behavior and fixed machine-policy controls. Record any required restrictions.
- [ ] Before team distribution, complete the organization's installer/signing/update-feed review and real installed-update checks. Record approved source/package hashes and restrictions.

Full Axiom's workspace knowledge catalog, Full-style state maintenance and registration remain edition-specific and are not added to Markdown. Do not infer acceptance from the test results, local candidate, source availability or silence. Full Axiom's prior candidates and CP/PDF/OCR holds remain separate.
