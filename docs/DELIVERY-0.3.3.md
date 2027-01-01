# Axiom Markdown 0.3.3 delivery record

## Candidate identity

Local unsigned portable Windows x64 candidate. The exact informational version, source commit, isolated state, payload hashes and folder are recorded in the generated package manifest and review packet. Earlier 0.3.2 and 0.3.1 candidates remain retained and separately unaccepted. No installer, association registration, publication, update feed or organizational distribution is implied.

## Change

The top-chrome Show/Hide file actions toggle and its row are absent until a workspace provides a file menu. Opening a workspace restores the toggle without changing the saved expanded/collapsed preference. File commands and their captured targets remain as implemented in 0.3.2. This closes the remaining visual finding from Ben's 0.3.2 review; it does not imply acceptance of that candidate.

## Verification

The source Release suite passed 442/442 when run serially. A preceding parallel run had an Avalonia headless UI test cleanup thread error; the serial rerun passed without a source change. The coding standards audit passed 574 maintained files with zero findings. Source native UI follow-up passed 15/15 and file actions passed 19/19, including absent toggle without a workspace and restored toggle after opening one. Exact package manifest verification and packaged native checks must pass before handoff. Human visual, keyboard, accessibility, DPI, exact candidate and Security review remain open under the linked checklist and ENH-270.
