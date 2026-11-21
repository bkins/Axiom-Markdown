# Axiom Markdown 0.3.1 delivery record

## Candidate identity

- Version: `0.3.1+ab752a8caedc`
- Source commit: `ab752a8caedc8d17b26593c776b6cbfe7e80a9ff`
- Candidate folder: `artifacts/Axiom-Markdown-0.3.1-ab752a8caedc-win-x64`
- Package: unsigned portable Windows x64; no installer, association registration, publication or distribution.
- The frozen `0.3.0+967dc97ebae3` and `0.2.1+9432d162414b` candidates are retained unchanged.
- The earlier local `0.3.1+f034eeba5dd9` package remains retained but is superseded; direct review found that its file-row double-click changed outline expansion.

## Changes in this follow-up

- Atomic replacement during explicit Save no longer retargets the open document to its temporary backup. A second Ctrl+S saves the original file.
- Single- and double-clicking a Markdown filename in Workspace Files opens the document without changing outline expansion. The disclosure toggle remains responsible for outline expansion.
- Ctrl+V inserts a supported clipboard bitmap as a recoverable image draft while preserving ordinary text paste when no bitmap is available. Explicit Save stores the image as an owned companion asset and writes a relative Markdown reference.
- The long View menu is grouped into six purpose-based submenus: Layout and focus, Navigation, Panels, Reading and preview, Editor, and Appearance and controls. Command IDs and feature gates remain unchanged.
- Immediate actions no longer use dialog ellipses: Paste clipboard image, Paste image, and Search folder contents.

## Verification

- Markdown Release solution: 442/442 tests passed.
- Coding standards audit: 572 maintained files checked, no findings.
- Focused native Windows probes passed: file actions 18/18, folder outline 15/15, and editor context/image workflows 36/36. The probes cover the repeated-save path, selected-row opening, group registration and labels, and recoverable Ctrl+V bitmap insertion.
- The exact packaged View menu is visually checked in the isolated Windows review app. Its six groups and child menus fit on screen and show only registered commands; “Show preview at editor caret” is disabled when unavailable.
- Exact-candidate file-tree review checks single-click open, disclosure expansion, and double-clicking both collapsed and expanded rows without changing expansion.
- The broad `--review-probe` currently terminates with an Avalonia `ArgumentOutOfRangeException` in `TopLevelHost.ArrangeOverride` while its shell check changes window layout. The same failure was reproduced on the frozen 0.3.0 candidate. Focused native probes and direct candidate-window checks pass; this legacy broad probe remains a known verification limit.
- Package file hashes are recorded in `payload/payload-manifest.json`; the outer candidate checksums are in `SHA256SUMS.txt`.

## Ben's review remains open

Use the exact candidate's [review checklist](REVIEW.md). In particular, review the View menu and the affected file, save and clipboard paths on a real workspace. Physical Windows clipboard formats, keyboard and screen-reader use, contrast and DPI, Security review, workplace installer/signing/update review, and organizational acceptance remain pending. No result here authorizes sharing with the Security Team or workplace distribution.

## Source and design records

- [User Guide](USER-GUIDE.md)
- [Markdown UAT follow-up](As-Built/MarkdownUatFollowUp.md)
- [Shared UI foundation](As-Built/SharedUiFoundation.md)
- [Design decisions](As-Built/DesignDecisions.md)
- [Review checklist](REVIEW.md)
