# Axiom.Ui

`WorkbenchPlainTemplateWindow` provides a shared review surface for creating a protected unsaved buffer from a plain Markdown template. Hosts supply the expander and own source selection, capability checks, identity rules, recovery and tab creation. The component never reads or writes template files.

Version 0.50.0 shares typed split/editor-only/preview-only view modes and applies their editor/preview geometry consistently. Hosts retain their available controls, per-tab persistence, focus, selection and scroll policy.
Version 0.49.0 shares a side-by-side external-change comparison and typed keep-local/reload/keep-editing choices. Hosts retain conflict detection, persistence, save and buffer policies.
Version 0.48.0 shares the scrollable, selectable, read-only document-details window; hosts supply document/recovery details and retain all identity and policy decisions.
Version 0.47.0 shares a visible keyboard-focus border for toolbar icons in both themes.
Version 0.46.0 shares Alt-alone/F10 menu focus and Alt-section routing. The router
offers accelerators only for menu groups present in the composed edition menu.
Hosts retain focus policy and menu presentation.

One maintained Avalonia UI component source for Axiom and Axiom Markdown. Version
0.10.0 shares scoped tab drag sessions, pointer threshold/close exclusions and
drop validation/feedback. Hosts own ordering, persistence and file moves. Version
0.10.0 shares scoped tab drag sessions, pointer thresholds/close exclusions,
drop validation and feedback; hosts own reorder/persistence and file moves. Version
0.9.0 shares the opaque-reference MRU/frozen-cycle tab history; hosts retain async
selection and metadata/document guards. Version
0.8.0 adds the common overflowing tab strip, tab header/identity/close surface and
shared tab styles. Host document/context/order policies remain separate. Version
0.7.0 shares the transactional shortcut editor, contributed gesture labels and
optional shortcut validation rules. Host storage and final policy remain separate. Version
0.6.0 adds the shared searchable command palette, contributed bindings/availability
and selection-only modal behavior. Version
0.5.0 adds common menu/button/context command binding, attached host contributions,
exact shortcut matching and the complete common Markdown-format action catalog.
Version 0.4.0 added immutable appearance palettes and contributed status regions. Version
0.3.0 adds shared outer-shell/body-grid composition and a common appearance/settings
dialog with host validation and temporary nested toolbar choices. Version 0.2.0
extended the 0.1.1 menu/icon foundation with shared title-bar regions, native
caption actions/compact-title fallback, common command/caption styles, toolbar
placement/visibility and the customization dialog. Host services, preferences and
available command contributions remain separate. ENH-280 extraction and ENH-281
parity delivery are still in progress.

Version 0.19.0 adds the common synchronized-scroll controller, token-guarded
user-scroll reader, native snapshot parsing and toggle presentation. Hosts retain
reading/transition/current-document gates and render/reset policy.

Version 0.18.0 adds the token-guarded source-block preview location script shared
by explicit caret navigation and the original Full synchronization adapter.

Version 0.17.0 adds renderer-backed preview preference fields and staged reset
contributions for navigation, source-line labels and preserved single line breaks.

Version 0.16.0 adds the shared original Unicode catalog and searchable keyboard
picker. Hosts keep captured-document insertion guards and Undo handling.

Version 0.15.0 adds common editor-option fields, staged reset and an AvaloniaEdit
visual adapter/line-ending marker. Both hosts already use this exact editor
dependency; text transformations and storage remain host services.

Version 0.14.0 adds shared offline Help topic/search/results/action controls and
passage navigation. Hosts supply edition-specific content, search, rendering and
browser policy; resize and walkthrough controls require their backing actions.

Version 0.13.0 adds editor-target authoring gesture classification. Hosts retain
their text transforms, dirty/identity/selection guards and Undo transactions.

Version 0.12.0 adds shared filename-filter visibility/clear/Escape/status behavior
and focus-preserving tree selection/ancestor reveal. Hosts retain their tree,
filter matching, safe listing, shortcut and opening services.

Version 0.11.0 adds a typed recent-document picker. Hosts supply labels, selected
values and history-only remove/clear callbacks; opening and missing-file policy
remain in each host. Help appears only when a host supplies its action.

The library references Avalonia and its AvaloniaEdit UI adapter. Hosts supply command callbacks, installed
capabilities, contextual availability and policy decisions. Missing capabilities
are not registered and empty groups are omitted. Unavailable commands stay visible
with a reason; invocation reevaluates availability. Hosts still enforce policy and
document safety inside the action/service itself.

Both applications use the same exact-version package mirrored in repository-local
feeds, with source commit and SHA-256 provenance; the component test project builds
the canonical source directly. No sibling
checkout, private service code, network runtime dependency or global feed change is
required to build/run either host. Package publication is separate from application
release publication. Both hosts must validate a common component update before it
is handed off as synchronized UI behavior.
0.19.1 also invalidates in-flight replies when synchronization is disabled, toggled or reset, even if the document token remains the same.
0.20.0 adds generic location-history bookkeeping with host-owned target validation, document opening and source/preview restore. Existing host collections can be adapted without changing other contributors.
0.20.1 recognizes fixed Alt+Left/Alt+Right defaults through the shared shortcut router; those gestures remain reserved from user reassignment.
0.21.0 shares the explicit wiki document-choice dialog. Candidates, root labels and actual navigation remain host-owned; no target is selected automatically and Cancel returns no path.
0.22.0 shares hierarchy-aware outline row presentation and a typed read-only structure browser with common source-position/task labels. Hosts retain parsing, node identities and current-source navigation guards.
0.23.0 shares saved-Markdown text-search query, actions, status and typed result rows. Enter/double-tap routes backed buttons; hosts retain search, cancellation, policy, result identity and document navigation. Unsupported Cancel/Close actions start hidden.
0.24.0 shares reversible workbench density and its optional backed Settings field. Hosts retain preference persistence and view policy; common toolbar minima remain28 compact/30 normal and tab font12/14.
0.25.0 shares finite pane-width clamping, retained editor/preview split geometry and independent column snapshots. Hosts own visibility, preferred widths, persistence and reset; rendering a constrained window need not overwrite preferred dimensions.

0.26 shares accessible focused-view exit/page controls and the token-carrying Escape/F11 preview keyboard bridge. Edition hosts retain mode restoration, source state and native browser policy.

0.27 shares the contextual action row's complete collapse and independent accessible toggle. Hosts contribute backed commands and own captured file context and storage.

0.28 shares a scrollable tool rail built solely from registered action descriptors. Hosts retain panel factories, live availability and source/domain policy; removed controls cannot activate stale contributions.

0.29 shares owned open-source tab-session lookup for external folder drops as well as tab reorder. Host move services retain path, dirty/conflict, review, confirmation and file mutation policy.

0.30 shares multiple-tree keyboard/context selection and batch-action metadata. Hosts register backed operations and retain path/selection preflight, mutation and partial-result policy.

0.31 shares explicit saved-item Copy/Paste, text Copy path and File Explorer action identities/titles. Hosts own snapshots, identities, destination review and OS adapters; this does not advertise an OS file-drop clipboard.

0.31.1 also shares the Windows Explorer presentation adapter using shell item identifiers, so spaces/commas are not interpreted as command-line separators. Hosts validate workspace context and register the action only when backed on Windows. COM/Win32 names retain their platform spelling.

0.32 shares generic H1-H6 tree hierarchy construction: source order, skipped levels, sibling/ancestor boundaries and host-created nodes. Parsing, lazy reads, fingerprints, navigation and expansion state remain host-owned.

0.33 shares capability-backed grouped editor context menus and captured editor selection/focus sessions. Hosts supply current-target and policy guards; stale document versions/targets reject actions, rectangular selections survive dismissal, and executed selection commands retain their own result.

0.33.1 defers dismissal restoration until native popup focus handling completes, and focuses before restoring caret/selection so rectangular selections survive native focus changes.

0.33.2 distinguishes a still-current editor target from a temporary execution guard: busy work blocks commands while dismissal can restore unchanged caret/selection for that same target.

0.34 shares native image-picker presentation with host-supplied supported patterns, title and starting folder. Returned storage items remain host-owned; validation, snapshot/import, source edits and asset persistence are edition services.
# Clipboard review

`WorkbenchClipboardReviewWindow` presents host-supplied choices, previews and explanations. It selects no format automatically and defaults to Cancel; clipboard capture, conversion and insertion stay with the host.

`WorkbenchCodeFenceTokens` maps host-provided fenced-code ranges and lexical tokens back to document offsets. `WorkbenchCodeColorizer` renders those tokens using the shared light/dark palette; language detection and tokenization remain host-owned.

`WorkbenchSpellingUnderline` draws host-supplied text ranges without knowing the dictionary or storing document state. Hosts clear and replace ranges as their own source revisions change.

`WorkbenchSpellingFields` supplies the shared enable and personal-dictionary controls; each host validates and persists its own settings.

`WorkbenchSpellingMenu` renders host-provided suggestions and ignore/dictionary actions. Hosts validate captured document state before applying a choice.

