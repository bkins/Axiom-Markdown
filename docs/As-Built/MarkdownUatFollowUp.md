# Markdown 0.3.1 UAT follow-up

This is a separate Markdown-host follow-up to findings from the 0.3.0 review. The frozen 0.3.0 package remains unchanged. Source work stays in the Axiom Markdown host and does not alter the current Axiom.Ui 0.52.0 package or Full Axiom's checkout.

## Atomic Save and file monitoring

`FileDocumentStore.WriteAsync` writes a sibling temporary file and replaces an existing document with `File.Replace`, briefly creating a backup path. Windows can report that atomic replacement as a rename of the watched document. `ExternalFileMonitor` now batches watcher notifications for 250 ms before classifying them. If the watched path exists when the event settles, it reports a content change at that original path; it reports a true rename when the old path is gone and the new path exists. Repeated explicit Save therefore keeps the open session and tab on its original document rather than the temporary backup.

The infrastructure regression uses the real file store and watcher. The native file-action probe saves a changed document twice, checks that the session path remains unchanged, and compares the resulting file text. Existing caret, selection and Undo checks remain in place.

## Workspace Files activation

An unmodified left-button press and release on the same Markdown file row opens the selected file through the existing guarded document-opening path. The disclosure toggle remains available for lazy outline expansion; drag gestures, modified multi-selection, heading navigation and context actions retain their current handlers. A double-tap on the filename now preserves the outline's prior expansion state instead of toggling it.

The native outline probe verifies that the selected-file activation path opens the existing document without changing saved bytes. Exact-candidate manual review checks single- and double-clicking the filename in both outline states, plus the disclosure toggle.

## Clipboard images and saved Markdown

When the editor is focused and the existing image-import command is available, Ctrl+V first checks for a supported clipboard bitmap. A bitmap uses the same guarded image-insertion command as the menu and remains in the recoverable draft. If no bitmap is available or clipboard reading reports a supported platform/IO error, the key event continues to AvaloniaEdit's normal text-paste handling.

Before explicit Save, the image remains encoded in the recoverable draft. During Save, `FileDocumentStore` extracts the bounded image into an owned companion asset and rewrites the data URI as a relative Markdown reference. This preserves recovery without writing an asset before the user deliberately saves, and keeps the saved Markdown compact. The existing 2 MiB per-image and 4 MiB per-document limits still apply.

The native editor-context probe drives Ctrl+V through a fixture bitmap and verifies a recoverable data URI, unchanged saved source, explicit asset creation and Save As asset retention. Actual Windows bitmap and image-file clipboard transfer remains a human review item.

### November 21 Explorer image-file follow-up

Ben's physical check of accepted candidate `0.3.3+86a5fd7a1186` confirmed screenshot bitmap and ordinary text Ctrl+V, but copying an image file in Windows File Explorer and pressing Ctrl+V did nothing. The shortcut inspected bitmap data only; the native editor has no image-file paste fallback. In 0.3.4, the Markdown host checks for exactly one supported local image file first, reads it through the existing bounded and policy-checked `ImageAssetSnapshotService`, and routes its snapshot through the same guarded draft insertion as bitmap paste. It handles the key before asynchronous clipboard reads and calls the editor's ordinary Paste when neither supported image representation is present. A recognized but invalid image file reports a status error. The review command and Paste clipboard image menu action can use the same file snapshot path; no shared Axiom.Ui or Full Axiom code changes.

The added native fixture check drives Ctrl+V with a file-path clipboard fixture and verifies the recoverable draft, original image hash, no asset before Save, and saved companion-asset behavior. It does not establish that Avalonia reads File Explorer's real file-list clipboard format on Ben's setup; exact 0.3.4 physical retest remains ENH-329. Ben's 0.3.3 signoff remains tied to that unchanged package.

## View menu grouping and labels

The Markdown host composes its existing View commands into six submenus: Layout and focus, Navigation, Panels, Reading and preview, Editor, and Appearance and controls. This is presentation-only: command IDs, availability checks, feature-policy gates, shortcuts and host actions are unchanged. Optional items still appear only when their command is registered.

The main menu labels for Paste clipboard image and Search folder contents have no dialog ellipsis because they act immediately. The shared editor context menu's Paste image entry receives the same visible and accessible name in this Markdown host. Image… and other items that open a picker or window retain their ellipses.

The native interaction probes assert all six groups, registered child command IDs, immediate-action labels and the retained image-picker ellipsis. Visual fit, keyboard navigation and accessibility remain part of exact-candidate human review.

## Review boundaries

The exact 0.3.1 local candidate is for Ben's UAT. Automated and native probe results do not establish human acceptance, Security approval, workplace distribution, signing, installation, publication or release. The image clipboard OS path and the menu's visual, keyboard, screen-reader, contrast and DPI behavior remain human checks.
