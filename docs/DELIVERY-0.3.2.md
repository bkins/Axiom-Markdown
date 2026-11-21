# Axiom Markdown 0.3.2 delivery record

## Candidate identity

- Version line: `0.3.2`; the exact informational version, source commit, state name, payload hashes and candidate folder are recorded in the generated package manifest and root review packet.
- Package: unsigned portable Windows x64 review candidate. No installer, association registration, publication, update feed or organizational distribution is implied.
- Retained candidates: 0.3.1+ab752a8caedc, 0.3.0+967dc97ebae3 and 0.2.1+9432d162414b remain unchanged and separately unaccepted.
- The first local 0.3.2+4838d03c98ff package remains retained as a failed verification attempt: its exact scroll probe ran before the current Preview was ready and reported five failed checks. The source probe was corrected to wait for the actual scroll context; a new commit and distinct package suffix are required before handoff. No product fault was established by that probe result.

## Source changes

ENH-341 names the opened root Workspace and internal directories Folder, with Open Workspace visible in Workspace Files only before one is open. ENH-342 keeps app/workspace controls in top chrome, moves document/view controls below it or to the side using existing preferences, and uses icons plus target-aware tooltips in the hideable file-action row. ENH-343 composes the same guarded file menu for Workspace Files, rendered Preview and saved-file tabs, with tab-only controls after the file actions. ENH-344 uses a checked Scroll Synchronization toggle tied to session state.

## Verification before packaging

- Release solution: 442/442 passed.
- Coding standards audit: 574 maintained C# files, zero findings; manual maintainability review completed.
- Source native checks: AXIOM-IN-064 13/13, tab, file-action and scroll probes passed. The right-click check dispatches native WebView2 pointer input to rendered Preview content.
- The older broad screenshot probe has an independent TopLevelHost layout failure reproduced in frozen 0.3.1; ENH-345 tracks it. This is not evidence that ordinary UI interaction crashes.

The exact packaged build needs manifest/hash validation and its own native checks after publication to `artifacts/`. Human visual, pointer, accessibility, DPI, candidate and Security review remain open under the linked checklist and ENH-270.
