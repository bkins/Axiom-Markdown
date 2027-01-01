# Axiom Markdown 0.3.4 delivery record

## Candidate identity

Distinct unsigned local portable Windows x64 review candidate. The exact informational version, source commit, isolated state, payload hashes and folder are recorded in the generated package manifest and root review packet. Ben's UAT signoff for `0.3.3+86a5fd7a1186` is preserved for that exact unchanged package. No installer, file association, release, update feed or organizational distribution is implied.

## Physical finding and change

On November 21 Ben reported that screenshot/bitmap and ordinary text Ctrl+V worked in 0.3.3, but copying an image file in Windows File Explorer then pressing Ctrl+V in the Markdown editor did nothing. The shortcut previously looked only for bitmap data. It now reads one supported local PNG, JPEG, GIF or BMP file from the clipboard, validates and snapshots it, and inserts its image data into the recoverable working document. Explicit Save creates the owned companion asset and relative Markdown reference. Unsupported clipboard formats continue to ordinary text paste, and an invalid recognized image file reports a status error rather than silently doing nothing. The original file is never changed.

## Verification and remaining gate

The source Release suite passed 442/442, the coding standards audit checked 574 maintained C# files with zero findings, and the source editor-context native probe passed 37/37 with independent saved-file hash verification. The native probe includes the new Ctrl+V file-image route and preserves the bitmap, Undo, Save As and original-file checks. A preexisting rectangle-selection timing check was made to wait for its actual restored selection; it had failed intermittently on both the unchanged 0.3.3 package and the new source before the probe adjustment. Packaged native checks, manifest/hash validation and an exact review packet are required before handoff. Fixture-based native checks cannot establish that Avalonia receives File Explorer's actual Windows clipboard format on Ben's setup. ENH-329 therefore stays In Progress until Ben retests one copied supported local image file in the new exact candidate. Security and organizational distribution remain separate under ENH-270.
