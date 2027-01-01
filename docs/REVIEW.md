# Axiom Markdown 0.3.4 review

Status: separate local unsigned Explorer image-file clipboard follow-up to ENH-329. The exact candidate identity is in its generated package manifest and root review packet. Ben accepted exact 0.3.3+86a5fd7a1186 for UAT; its package remains unchanged. Retained 0.3.2, [0.3.1](REVIEW-0.3.1.md), 0.3.0 and 0.2.1 candidates keep separate histories. This checklist does not imply 0.3.4 candidate acceptance, Security approval, release or organizational distribution.

## Automation evidence

- [x] The prior 0.3.0 baseline records source evidence for all 98 reviewed Full/Markdown assignments, plus the Markdown-only walkthrough and diagnostics. Its delivery record remains in the frozen 0.3.0 candidate.
- [x] Markdown Release solution passed 442/442 and the coding standards audit checked 574 maintained C# files with zero findings; Axiom.Ui 0.52.0 remains unchanged.
- [x] Source editor-context probe passed 37/37 with independent saved-file hash verification, including Ctrl+V file-image routing, bitmap paste, safe draft insertion, original-file retention and explicit Save asset behavior. Packaged verification is recorded separately in the candidate packet. The prior 0.3.3 UI 15/15 and file-actions 19/19 checks remain in its retained packet.
- [ ] Exact 0.3.4 package manifest, native probe output and SHA-256 verification are recorded in [the delivery record](DELIVERY-0.3.4.md) and candidate packet after packaging.

Automated checks do not replace the human review below. The 0.2.1 crash occurred in the old item-template lambda while Avalonia recycled a virtualized row; “Other item” was the selected heading, not evidence that the document text was malformed.

## Human review

Ben accepted the 0.3.3 candidate UAT. For 0.3.4, focus on the Explorer image-file paste regression below; the [AXIOM-IN-064 UI checklist](REVIEW-UI-FOLLOW-UP.md) remains available for cumulative checks. The broad screenshot probe has a baseline failure separately tracked as ENH-345.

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
- [ ] In a disposable workspace, copy one supported local PNG, JPEG, GIF or BMP in Windows File Explorer and press Ctrl+V with the Markdown editor focused. Confirm its image enters the recoverable draft, Undo removes it, explicit Save creates one owned companion asset and a relative Markdown reference, and the original image file stays unchanged. Repeat a screenshot/bitmap and ordinary text paste to confirm their previously reported behavior still works. Report the exact file type and outcome under ENH-329.
- [ ] Have Security review the source, architecture, retained/excluded features, dependencies/notices, local plaintext drafts/cache, network/process behavior and fixed machine-policy controls. Record any required restrictions.
- [ ] Before team distribution, complete the organization's installer/signing/update-feed review and real installed-update checks. Record approved source/package hashes and restrictions.

Full Axiom's workspace knowledge catalog, Full-style state maintenance and registration remain edition-specific and are not added to Markdown. Do not infer acceptance from the test results, local candidate, source availability or silence. Full Axiom's prior candidates and CP/PDF/OCR holds remain separate.
