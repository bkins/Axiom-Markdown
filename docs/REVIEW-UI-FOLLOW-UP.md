# AXIOM-IN-064 source follow-up review

This checklist covers ENH-341–344 in the current source build. It is separate from the retained 0.3.1+ab752a8caedc candidate checklist. No exact packaged candidate or acceptance is claimed here.

- [ ] With no workspace open, confirm **Open Workspace** appears in Workspace Files. Open a workspace with an empty folder and a nested folder; confirm the left button disappears and File > Open Workspace can switch roots.
- [ ] Inspect the top chrome with default and previously customized toolbar preferences. Confirm only app/workspace controls appear beside the hamburger, while document and view controls remain below it or on the side. Check both themes, tooltips, keyboard focus and saved toolbar choices.
- [ ] Expand the hideable file-action row. Confirm it shows icons without a visible file path/name, and each icon's tooltip and screen-reader name identify its action and selected target. Change selection, collapse the row and confirm no document bytes change.
- [ ] In a disposable workspace, right-click the same saved file in Workspace Files, its rendered Preview and its tab. Compare applicable actions, order and enabled state. Confirm tab-only Close and Move tab follow separately. Try a dirty file, an external/unsaved tab, a workspace switch, canceled dialogs, keyboard context access and a Preview link.
- [ ] In split view, turn Scroll Synchronization on and off using the checked button and View command. Confirm the visual, tooltip and screen-reader state, keyboard operation, both themes and paused state in Editor-only, Preview-only and reading views. Confirm source, caret, selection, Undo and scroll position stay intact.
- [ ] Complete physical pointer and 100/150/200% DPI checks on a later exact candidate. Candidate acceptance, Security review and distribution approval remain separate.
