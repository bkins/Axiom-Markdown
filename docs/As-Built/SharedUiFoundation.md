# Shared UI foundation

## ENH-339 / UI-063 plain-template review

Axiom.Ui 0.43.0 shares `WorkbenchPlainTemplateWindow` across both editions. The window owns title editing, validation, expanded read-only preview and Create/Cancel presentation; each host supplies the expansion callback and retains its document, recovery and policy operations. Axiom.Templates 0.2.0 owns bounded local Markdown template reading (4 MiB), BOM-aware decoding and one-pass title/date expansion with host-recognized identity removal. Both hosts protect a new unsaved buffer before publishing its tab and reject inherited document identity. Full's existing workspace creation flow still chooses a destination, enrolls, previews and writes through its existing managed mutation path.

Shared headless tests cover live preview updates, title validation, preview truncation, bounded source reads and source preservation. Host checks separately cover cancellation and recovery; native interaction and human accessibility review remain separate acceptance work.

ENH-331 source complete: shared UI 0.36.0+907fece36ebe maps host-supplied C# fence ranges and tokens to source offsets and renders the common light/dark colors. Markdown maintains a colorizer per tab, clears stale tokens on edit and refreshes on the editor timer even when the preview is unavailable; Full retains its existing live structure and tokenizer. Native probes cover source, tab and Undo behavior; cross-edition regression passed 968 tests; human visual review remains open.

ENH-329/330 in progress: shared UI 0.35.1+56bae7da750b provides clipboard review and capability-filtered context access. Axiom.Clipboard 0.1.2+c9cf32bbff56 shares bounded HTML fragment extraction, conversion orchestration and web-link formatting. Host-owned renderers, policies and image persistence remain independent. Both editions passed 962 aggregate tests; read-only real Windows text/HTML capture passed in each. Owned fixture tests cover choices, cancellation, recovery, Undo and image files. Real bitmap/file transfer and human acceptance remain open.

ENH-280, first implementation slice; October 30, 2026 Pacific. The approved 98-row inventory remains the scope baseline. This is a development checkpoint, not a new review candidate or completion of the shared-shell/parity workstream.

## Responsibilities

`src/Axiom.Ui` is the single canonical component source. It references Avalonia 12.1.0 only. Separate files own command definitions, availability, registration/execution, menu controls, grouped-menu composition/keyboard opening, icon rendering and the common vector catalog. Host callbacks own operational behavior and error handling; the component has no application, infrastructure, state, renderer, network or process dependency.

`WorkbenchCommandRegistry` registers only commands whose required installed capability is present. Unknown commands have no invocation route. Availability is evaluated at menu creation/refresh and again before execution; policy/context denial keeps a command visible and explains why it is disabled. Action services continue to enforce policy independently. Registration rejects duplicate supported IDs.

Markdown supplies stable IDs for existing main-menu actions and capabilities for optional features physically included in that host. Menus refresh from effective policy when opened and during the existing settings lifecycle. Full Axiom adapts its existing dispatcher/context for Workspace Actions; main-menu groups also use common composition and section opening. Both hosts use the common vector renderer/catalog. Full Axiom's other static menu leaves and both window coordinators remain host-owned.

## Distribution and maintenance

Both applications reference exactly `[0.1.1]` from their own `dependencies/ui-feed`. Component identity is **0.1.1+15ed317c6335**, source commit `15ed317c6335e7ec7590bf018dd937916003d948`, package SHA-256 `97C7442ECF461CD96971896CA797897C7BCF3580FE68C6B43E568B874410BE11`. Repository-local manifests retain source hashes and provenance. NuGet source mapping restricts `Axiom.Ui` to the local feed; other dependencies use nuget.org. Older component versions are retained.

`Publish-SharedUi.ps1` requires committed component/package-script source and emits an immutable package plus source/commit/hash manifest. `Update-SharedUiConsumers.ps1` preflights consumers, refuses replacement of a different same-version package, updates exact references, and optionally tests every supplied solution and compares output DLLs with the package assembly. Ordinary builds require no sibling checkout or global feed change.

The component test project builds canonical source directly. Both applications load the same packaged DLL, so their informational-version build properties cannot silently recompile or stamp different shared assemblies. Source commits are local until pushed; a provenance URL alone does not establish remote publication.

## Verification and boundaries

Six shared tests exercise feature-present/absent configurations, empty-group collapse/order, duplicate IDs, denial after menu creation, availability/reason refresh and live icon foreground/caption sizing. Both host regression suites and owned-window native probes supplement these checks; see the canonical development checkpoint for exact results. Automated standards checks supplement a separate responsibility review.

The component contains no CP/AI/classification/relationship service implementation. Markdown policy, sanitization/trust notices, included services and physical exclusions remain host-owned. Identities, state directories, feeds, registration/defaults and retained review candidates are unchanged. Native probe evidence is not physical visual/accessibility/DPI acceptance or organizational Security approval.

## Remaining work

The October 30 evidence above remains the 0.1.1 foundation baseline. The October 31 continuation below advances title/caption and toolbar composition. ENH-280 still owns remaining body/frame, theme/appearance-settings composition and complete menu/context/shortcut convergence. ENH-281 tabs/navigation/authoring/preview/Help gaps remain pending; future slices use the same package and consumer-validation workflow before distinct exact application candidate handoffs.

## October 31: shared chrome and toolbar, ENH-284

Both hosts now consume **Axiom.Ui 0.2.0+9c33416d7d60**, source commit `9c33416d7d60f6093bee52e324c17f7e4c9794e8`. Package SHA-256 is `E316329849AFF92C7B67611923665297ABDE1D880AC362BA9CA8D4C6E45C5067`; both host DLLs match SHA-256 `782B2CE38FD04965934FDC1139189EA32D14A94CB3409FC2B0AC0F652761DAF9`. Older components and their manifests remain retained.

`WorkbenchTitleBar` owns command/title/caption regions; `WorkbenchCaptionButtons` owns native roles and minimize/maximize/restore/close actions, preserving host close guards. `WorkbenchWindowChrome` owns compact Windows decoration versus system fallback. `WorkbenchCommandPanel` and WorkbenchStyles.axaml replace duplicated command/caption style declarations. Shared styles preserve quiet/rounded options and accessible native caption geometry.

`WorkbenchToolbarLayout` places contributed controls at top or side, preserves the mandatory menu, filters unsupported contributions and reevaluates contextual visibility. `WorkbenchToolbarWindow` owns reorder/show/hide/location/Apply/Cancel/Reset and receives the shared command source. It offers only toolbar IDs with a registered action in that edition; registered but policy-disabled actions remain visible as choices because their backing implementation exists. IDs from saved settings that are currently unsupported remain preserved when the visible choices are applied. Full Axiom's dialog is a thin domain-model adapter; it retains its Core command definitions, preferences and context rules. Markdown contributes five supported toolbar commands and stores a selected-ID string plus a side-placement flag, with backward-compatible defaults. Duplicate/empty/malformed preference IDs are rejected without rewriting the source settings file; unavailable contributions do not create controls.

Verification: full 579, Markdown 127 and shared 13 tests pass; the source audit covers 220 files. Markdown's 44 native checks include placement/order persistence, all-hidden collapse, top restoration without duplicated controls and text/dirty/caret/Undo retention. Full native customization passes eight checks; Win32 title/menu/caption hit regions and maximize/draft retention also pass. A separate physical tab-click probe stops at its ownership guard because another process covers its target; that pointer check is unverified, not passed. The existing ENH-282 preview issue remains separate.

No new application review package, installed copy or release/feed publication is introduced by this source checkpoint. Parent ENH-280 and later parity work remain open.

## October 31: shared shell and settings, ENH-285

Both hosts consume **Axiom.Ui 0.3.0+7dd94a6cfe77**, source `7dd94a6cfe7796ba666ae0a14b4a11098ae6b8eb`, package SHA-256 `8BA0888EA32150E54C3F9735E334D593CF43E2440D27A0EE00EF4FFD9B61EB74`. The identical loaded DLL hash is `B29802009B6808961625791D79DC3DD34B505ABA35A9D52A02AB03C104BED0FC`.

`WorkbenchShell` composes host header/notice, footer, side-command and body regions without constructing feature services or document models. `WorkbenchFrame` supplies the common six-column/three-row workbench grid. Hosts retain their pane content, active layout/state rules, discovery variants and persistence; shell composition occurs at startup, not on each appearance change.

`WorkbenchAppearanceFields` owns the five common appearance/editor controls and input validation. `WorkbenchSettingsWindow` owns Apply/Cancel/Escape, validation feedback, optional Help/actions and a temporary nested toolbar selection. Each host supplies validation and maps the UI value record to its existing preference record. Full Axiom's SettingsWindow contributes font family, tab width, dictionary/spelling, preview/discovery and Reset/Help controls. Markdown contributes navigator/outline controls and keeps its 10–32 font range; full Axiom retains 8–40. Neither host writes preferences before the parent dialog applies. Applying nested toolbar choices then cancelling parent Settings therefore changes neither persisted settings nor the active toolbar.

Tests cover cancelled drafts, typed host results, rejected common/host fields, nested toolbar cancellation, shell region order/document retention, and preservation of full-only preference fields. Total passing regression cases: 726 (Full 581, Markdown 127, shared 18). Native results: Markdown 48; full personalization/settings 12. Both hosts verify Apply/persistence, Cancel retention and text/dirty/caret/Undo preservation. Physical input, accessibility/DPI and ENH-282 remain separate review scopes.

This extends the retained 0.1.1/0.2.0 evidence rather than changing their packages. ENH-280 remains open for remaining theme/status and command-surface convergence; ENH-281 parity remains pending. No new application candidate or remote publication is introduced.

## October 31, 2026 — shared appearance and status regions (ENH-286)

Axiom.Ui 0.4.0 adds one immutable palette for System/Light/Dark and a contributed status-bar layout. Both hosts retain existing messages, recovery/version/statistics, progress and details actions; application services and persistence remain host-owned. Explicit choices override system appearance; the System choice follows the effective theme. Native checks verify both explicit themes and retained status contributions without changing editor state. This continues ENH-280; command contribution convergence remains active.

## October 31, 2026 — shared command contributions and complete formatting catalog (ENH-288)

Axiom.Ui 0.5.0 supplies one presenter for menus/buttons/context commands, attached host contributions, exact shortcut matching and the 17-action common Markdown formatting catalog. Full Axiom contributes 115 existing declarative controls and its context snapshots through the original CommandDispatcher; busy, mutation, identity, policy and effective shortcut guards remain authoritative. Markdown menus, five toolbar actions, editor/folder contexts and folder actions use the same presenter. Stale folder contexts cannot invoke a different folder. Native editor Undo/Redo behavior and full shortcut overrides remain unchanged.

Both Format menus now expose the common catalog. This delivers approved UI-051 source parity (inline code, paragraph/H3, rule, callout and strikethrough) through existing edit services; human acceptance remains separate. ENH-280 shell extraction is complete; ENH-281 parity continues with palette/shortcut editor and tabs/files next. Intrinsic pane state and domain operations remain host contributions.

## October 31, 2026 — shared command palette (ENH-289)

Both hosts use Axiom.Ui 0.6.1's searchable palette window and common result-entry type. Hosts contribute effective shortcut labels, installed commands and availability; the window filters missing commands, shows denial reasons, rechecks selection and returns an ID without executing it. Hosts restore focus and retain execution authority. Full Axiom's former window is a small adapter over its dispatcher/context/hidden-command rules. Markdown gains File → Command palette and Ctrl+Shift+P.

Markdown waits for an in-flight owner-reactivation file check before dispatching the selection. Editor commands restore the captured selection only when the same tab and source are still current; changed source requests reopening the palette. This fixes a focused native regression where the selected action could be dropped while the owner was busy. Search/Cancel do not write preferences or document content.

The full Markdown probe remains blocked by the separately owned ENH-287 preference replacement failure. A focused owned-window probe avoids preference writes and independently verifies the palette; it does not accept or fix that storage issue. Existing ENH-282 and human/Security/candidate gates remain separate.

## October 31, 2026 — shared shortcut editor and Markdown bindings (ENH-290)

Axiom.Ui 0.7.0 shares shortcut rows, accessible labels, validation display, Apply/Cancel/Reset staging and live contributed gesture presentation. Full Axiom's small adapter retains its existing Core ShortcutConfiguration validation, conflict/reserved-key policy, version and SQLite persistence. Markdown uses capability-provided fields, protected editing/menu keys and separate atomic shortcuts.json storage in its own state root. Neither host adds excluded services to the component.

Markdown commits storage before replacing runtime bindings. Invalid configuration falls back to defaults with a status message and leaves the saved file intact; failed writes cannot partially apply a new runtime map. Retired command IDs do not acquire invocation routes. Prior explicit bindings can take precedence over newly introduced defaults; new edits must resolve their conflicts. Menu gestures, toolbar hints and palette entries show effective bindings without stale default text. Source save defaults remain Ctrl+S current / Ctrl+Shift+S all unless explicitly customized; native editing, menu access and AltGr remain protected.

Native Markdown checks cover conflicts, fixed entries, Apply/persistence/reload, effective labels/dispatch, Reset+Cancel, Reset+Apply, dirty-tab retention and unchanged saved documents. Full's existing native command/shortcut workflow still passes. ENH-287's editor.json replacement observation remains separate; this feature uses its own shortcut store and does not resolve that broader finding.

## October 31, 2026 — common tab surfaces and captured actions (ENH-291)

Axiom.Ui 0.8.0 supplies one horizontal overflow ListBox strip, shared styles and a reusable title/identity/description/close header. Full Axiom binds its existing DocumentTab model and captured close/context handlers to that header; its document/session/drag policies remain unchanged. Markdown uses EditorTab data items with the same strip/header, retaining each existing editor instance, buffer and Undo stack instead of using a fixed-height TabControl.

Markdown tab context actions capture their target: Close, Move left/right and existing folder-based Rename/Move/Duplicate/Recycle/Copy path/Reveal. Closed or retargeted tabs and changed folder/path contexts fail availability checks; file mutations require saved, conflict-free content. Dirty Close retains Save/Discard/Cancel. Keyboard context access uses the focused header's target. Reorder suppresses selection activation and preserves the active editor. Left/right order changes are session-local here; UI-026 pointer drag/persistence and UI-027/028 cycling/recent navigation remain subsequent slices.

Full Axiom intentionally retains its existing policy of selecting the dirty close target before prompting, including after Cancel. Markdown can retain another active editor when canceling a captured inactive-tab close. The shared view does not replace either host's document confirmation rules. Overflow has a separate scrollbar row and usable close controls; narrow/long-name checks pass without changing source or saving dirty content.

## October 31, 2026 — shared MRU keyboard tab navigation (ENH-292)

Axiom.Ui 0.9.0 owns one opaque-reference tab-history model: MRU tracking, a frozen cycle while Control is held, wrap/reverse, commit on release and stale-target skipping. Equal-valued tab models remain distinct instances. Full Axiom retains its existing serialized selection queue, metadata/session guards and cycle semantics; only its duplicated history algorithm is replaced.

Markdown adds Ctrl+Tab/Ctrl+Shift+Tab and View/palette Next/Previous document commands. Manual selection, release/deactivation and close reset the cycle appropriately. Switching keeps each editor instance, dirty buffer, caret, selection and Undo; the selected tab scrolls into view. A native red/green check found that the outer TextEditor was not receiving typing focus after replacement. Activating the attached text area after layout fixes that handoff; all repeated native steps now record the owned window active and its AvaloniaEdit TextArea focused.

The UI model has no document/file/state-store dependency. Pointer drag/persisted order and recent-document services remain UI-026/028 follow-ons. Human physical input, accessibility/DPI and existing candidate/Security/ENH-282/287 gates remain separate.

## October 31, 2026 — scoped tab drag and remembered order (ENH-293)

Axiom.Ui 0.10.0 owns one tab pointer/drop controller and scoped drag state: left-button press, six-pixel threshold, close-button exclusion, opaque session token, still-open source/target validation, host change guard and shared target feedback. Full Axiom contributes its original async reorder/session persistence and retains explorer drag integration through the active session source/token/folder snapshot; its mutation, workspace and metadata guards remain authoritative.

Markdown uses the same controller and stores explicit order in separate versioned tab-order.json metadata. Exact recovered draft identity wins over saved-path matching; known explicitly reopened paths regain their relative order, and unknown tabs keep stable relative order. Loading metadata reads no document paths and opens no documents. Existing recovery-only startup and dirty-document decisions remain unchanged. Reorder preserves active/editor instances, caret, selection and Undo. Invalid metadata falls back without rewriting the original file; order-save failures leave document content untouched.

Automated state tests reject foreign/expired sessions, closed sources/targets and change-guard denial. Native event checks verify persistence/reload and retained editor state; they do not establish physical pointer drag. UI-040 tab-to-folder moves in Markdown remain separate, and Full's existing explorer move service is retained. Prior pointer-ownership guard results and candidate/Security/ENH-282/287 limits are not superseded.


## October 31, 2026 — shared recent-document picker (ENH-294)

Axiom.Ui 0.11.0+3acd311cbf5f provides WorkbenchRecentWindow<TValue> and immutable contributed entries. The picker returns the captured host value and delegates history-only Remove/Clear; it owns no document, filesystem, workspace or storage service. Selection-dependent controls disable when unavailable, updates serialize, callback failures remain visible, and Help appears only when supplied. Full retains its SQLite recent limits, typed workspace identity, safe workspace switch and missing-file rules through a small adapter.

Markdown contributes a separate versioned recent-documents.json store, up to 100 unique successful open/save paths in newest-first order. Metadata loading opens no documents; malformed/unsupported history is preserved. Opening history reuses an existing dirty tab, missing paths produce a status message without changing the current tab, and Remove/Clear leave files, drafts and open tabs intact. History recording errors do not turn a successful document operation into failure. Startup recovery behavior is unchanged.

Both hosts use the identical immutable component package and assembly. Automated store/control/Full-adapter tests and the isolated native Markdown recent probe cover typed selection, workspace identity, Help capability, dirty source/selection/Undo retention, missing/failed opens, save, cancel and history-only forgetting. Source implementation does not establish human acceptance or resolve ENH-282/287, physical input/DPI, installed-update or Security gates.


## October 31, 2026 — filename filter and active-file reveal (ENH-295)

Axiom.Ui 0.12.1+e9a88d884e12 owns WorkbenchFileFilter behavior and WorkbenchTreeNavigation focus/ancestor/reveal helpers. Both hosts retain their own safe directory listing, matching/tree models, command/shortcut registries and document-opening policies. Show focuses the query; hiding or Escape retains it, explicit Clear removes it, and a status indicator describes active matching or a hidden active file. Full content-search remains a separate backed action; Markdown does not display an unbacked content-search control.

Markdown exposes Show filename filter with Ctrl+Shift+L and explicit Clear, retaining query when hidden. Refresh/F5 and tab/document activation reconcile the active saved file, expand its ancestors and select/bring it into view without stealing typing focus. A nonmatching query remains in place with hidden-file feedback. WorkspaceTreeNode now notifies expansion changes so realized containers update after tab activation. Original files, dirty source, selection, caret and Undo remain attached to their editor.

Native red/green evidence in 0.12.0 showed that focusing the TreeView itself left focus empty on Escape. The immutable 0.12.1 fix focuses the selected realized item (with an empty-tree fallback); both hosts use that helper. The failed run is retained alongside the passing run. Source verification remains separate from physical input/DPI, human candidate and Security acceptance, ENH-282 preview and ENH-287 preference storage.


## October 31, 2026 — shared authoring gesture routing (ENH-297)

Axiom.Ui 0.13.0+7ea0d1618b3c supplies a small editor-target gesture classifier for Enter, Tab/Shift+Tab, Delete/Backspace and Shift+Enter. Ctrl/Alt/navigation/unrelated input remains with its existing owner. The shared UI layer owns no document parsing, transformations, editor implementation or persistence. Full maps classified gestures to its original list service, deletion, command-dispatched hard break and identity/rectangle/transition safeguards.

Markdown attaches a tunnel handler to each retained editor TextArea. Only the current, focused, writable editor outside busy/closing and rectangular selection can apply the established list/hard-break transforms. Unchanged transforms leave native editing available. Changed transforms replace source in one Undo update and restore the returned selection; they never save the document. The existing list service retains canonical-identity and code-block safeguards. Full retains its own service and command policies.

The isolated native Markdown probe exercises LF/CRLF unordered/ordered/task continuation, blank exit, ordered indentation/outdent, whole-item Delete/Backspace with renumbering, hard breaks including literal code, and single-step Undo. Shared classifier tests preserve editor-focus and modifier boundaries. Human physical input, exact-candidate, Security, ENH-282 preview and ENH-287 preference-storage gates remain separate.


## October 31, 2026 — shared offline Help (ENH-298)

Axiom.Ui 0.14.1+52ae7258eead provides contributed topic/search/result controls, close and optional resize/walkthrough actions, and passage navigation/highlighting. Hosts supply only their own guide, search adapter, reader control and browser policy. The component contains no guide, native webview dependency or optional domain module. Full HelpPanel is now an adapter retaining its guide/command appendix, search service, renderer, theme and navigation boundaries.

Markdown embeds docs/USER-GUIDE.md directly as its own assembly resource. Its retained export/parser backend supplies offline body search; the small HelpSearchService follows the original Full implementation without bringing Full-only services into the edition. Help > Offline User Guide and F1 open a nonmodal embedded right pane; navigator focus selects filename-filter guidance, editor focus selects Documents. Close restores the prior outline layout and editor focus. Resize is session-only and bounded to leave editor space. Settings and Recent documents expose applicable Help in windows owned by their modal dialog; Markdown omits the unbacked walkthrough action.

The Markdown Help renderer uses the existing sanitizer, a separate native cache and PreviewBrowserPolicy. External resources/navigation and new windows remain blocked; any sanitation or blocked-image notice stays separate from search status. Help never invokes document, network or process commands. Source, selection/caret, Undo, dirty state and saved bytes remain independent of Help input.

A 0.14.0 native check showed that sibling-based passage traversal failed with renderer block wrappers. Immutable 0.14.1 navigates a DOM range bounded by the selected heading and the next heading, preserving common passage search/highlight behavior in both editions. Earlier failed evidence is retained. Focused native tests verify actual rendered DOM highlights and routed typing into both Help and editor. Surface captures omit hosted webview pixels, so they remain layout evidence.

The legacy broader EverydayUseProbe passed its Help section but then entered an unrelated held CP fixture and failed its semantic-consent default assertion. This is ENH-299, held for separate investigation; the broader suite is not claimed passed and no further CP work is authorized by this Help change. A new focused --offline-help-probe exercises only the owned Help fixture. Human physical input/DPI, exact-candidate/Security, ENH-282 preview and ENH-287 preference-storage gates remain separate.


## November 1, 2026 — shared editor options and staged reset (ENH-300)

Axiom.Ui 0.15.0+ba136613fd76 owns the common current-line/nonprinting/tab-width fields, staged editor reset and AvaloniaEdit visual adapter. Both hosts use original Full font bounds8–40 and tab bounds1–8; fractional tab width is rejected. The adapter retains document instances, source, caret/selection and Undo; a single zero-document-length line-ending marker paints paragraph symbols without rewriting LF/CRLF. Full's duplicate marker classes were removed.

This deliberately supersedes the initial Avalonia-only component dependency rule: the shared UI also references Avalonia.AvaloniaEdit12.0.0, already present at that exact version in both apps. Keeping its visual adapter/glyph once prevents duplicate maintenance. Core, Infrastructure, optional-domain services and storage remain outside the library. Hosts call ConfigureEditor/ConfigureEditorReset only when they supply the backing editor and defaults.

Markdown persists highlight/nonprinting/tab width with backward-compatible defaults. Reset changes draft editor options only until Apply; Cancel retains prior persisted/runtime choices. Appearance, menu/title style, toolbar, navigator/outline and policy remain separate. Full keeps its original font, preview and spelling reset contributions; personal dictionary/layout choices retain their prior behavior. Contextual Help is backed in both editions. Focused native Markdown checks verify staging, persistence, reset/cancel, bounds and dirty/source/Undo invariants. ENH-276/282/287 and held CP finding299 remain separate; a successful current settings run does not resolve the intermittent preference-storage finding.


## November 1, 2026 — shared Unicode picker (ENH-301)

Axiom.Ui 0.16.0+fa3a2591b496 owns the original symbol/emoji catalog and search/selection/keyboard/Insert/Cancel window. Full retains a minimal UnicodePickerWindow adapter and its original source/identity/insertion/Undo policy. Hosts may contribute a catalog; glyphs remain complete strings rather than individual UTF-16 characters. Missing matches disable Insert; arrows can select a result while the query retains focus.

Markdown exposes Format > Insert symbol or emoji and the command-palette entry. It captures tab, source and selection, then rechecks the active/open/writable target after the dialog. Changed buffers are refused; canonical identity and rectangular/read-only targets are unavailable. Cancellation changes no document state. Accepted glyphs replace the captured selection in one Undo update and return focus to the editor without saving.

Shared tests cover original multi-codepoint warning glyphs, empty search results/cancel, contributed catalogs and keyboard selection. Focused native Markdown checks exercise actual routed query input/Enter, selection replacement, Undo, stale-source denial and identity/read-only guards. Full's existing native authoring probe continues to exercise the retained adapter and one-Undo insertion. Physical typing/font coverage/DPI and human/candidate/Security acceptance remain separate, alongside ENH-276/282/287 and held299.


## November 1, 2026 — shared preview preferences (ENH-303)

Axiom.Ui 0.17.0+d88d3a4306fe owns common preview navigation, source-line label and single-line-break fields plus staged reset. Line labels depend on visible navigation; hiding navigation disables that control while retaining its value. Both hosts contribute their renderer-backed preference mapping; Full retains existing defaults, dictionary, appearance and host reset behavior.

Markdown adds backward-compatible ShowPreviewNavigation=true, ShowPreviewLineNumbers=false and PreserveLineBreaks=true preferences. RenderWithReport accepts these options after its existing trusted-image argument and forwards them through the same sanitized rendering path. Export captures the current unsaved buffer and PreserveLineBreaks together before the destination/review flow; existing policy, cancellation, overwrite/path and saved-source protections remain authoritative. No source text or line endings are rewritten by display settings.

Focused native checks require the rendered document's token to match the current tab, then inspect actual annotation links/line text and paragraph breaks for enabled/disabled settings. HTML exports use the same production snapshot helper and contain unsaved buffer text with the selected break behavior. Reset is staged; Cancel retains persisted values. Current stable rendering shows no failure notice, but this scoped pass does not resolve earlier ENH-282. ENH-276/287/302, held299 and human/candidate/Security/physical gates remain separate.


## November 1, 2026 — shared preview location and caret action (ENH-304)

Axiom.Ui 0.18.0+706b228d326f provides the original token-guarded source-block location script, with JSON-quoted tokens and invariant nonnegative offsets. Full retains its source/ready/transition/synchronization policies and uses the common script for its existing source positioning and anchor restore. The command now exposes current-preview availability rather than offering an unready action.

Markdown contributes View > Show preview at editor caret, palette and toolbar actions. Fresh default toolbars include it; existing explicit toolbar order/visibility remains unchanged and customization exposes the new contribution. Browser navigation acknowledges the current token before enabling the action, and hidden/stale/empty previews remain unavailable. Actual script invocation independently checks the rendered token; a refusal invalidates the acknowledgment until rendering confirms a current page.

The action scrolls within the source block at the existing caret without changing editor caret/selection, document source, dirty state or Undo. Native verification uses a long document and actual toolbar command, checks the requested block's browser position, and independently rejects a foreign DOM token and stale source structure. It verifies hidden-preview availability, restore and unchanged saved bytes. Physical pointer/typing, DPI and human/candidate/Security gates remain separate; ENH-282 and other deferred/held findings are not resolved by this scoped result.

## November 1, 2026 — shared synchronized scrolling (ENH-305)

Axiom.Ui 0.19.1+a641259475af owns editor/preview scroll coordination, token-guarded browser user-scroll sampling, snapshot parsing, feedback suppression and toggle presentation. Hosts supply the active editor, opaque document identity, rendered token/source, script execution and error reporting. Late responses are rejected after document/editor/token/source changes or synchronization disable/toggle/reset; timer ticks cannot overlap. Editor subscriptions are removed on detach/disposal.

Full retains its ready/reading/source/transition gates and anchor/reset policy. Live preview replacement preserves the user-scroll counter; document replacement resets it. Markdown adds the View/palette/toolbar session toggle, starts independently, and synchronizes only split view with an acknowledged current preview. Each tab editor is attached/detached explicitly. Current render confirmation schedules editor-to-preview alignment when enabled. Reading mode remains independent. Existing explicit toolbar customizations are retained; fresh defaults include the toggle.

Tests exercise malformed/double-encoded snapshots, late replies, concurrent ticks, feedback suppression and live-replacement counter retention. Native checks cover both scroll directions, disabled/reading independence, tab/render changes, retained source/caret/selection/Undo and unchanged saved bytes. DOM readiness and host acknowledgment are separately awaited in the Markdown probe; the initial early-assertion result is retained. Physical wheel/focus/DPI, large-document latency, exact-candidate/human/Security gates and ENH-276/282/287/302 plus held299 remain separate.

## November 1, 2026 — shared Back/Forward location history (ENH-306)

Axiom.Ui 0.20.1+4e352b371a1b owns generic location-history stack bookkeeping: departure clears the forward branch, traversal consumes candidates, and only successful restoration records a return. Hosts retain target validation, opening, missing-target handling and position restoration. Full adapts its existing back/forward collections, preserving other contributors and existing path/transition/dirty-buffer policy without changing excluded tool behavior.

Markdown contributes View/palette/toolbar Back/Forward and fixed Alt+Left/Right bindings. The shared shortcut parser now recognizes those reserved navigation defaults; red/green cases reproduce and verify the original arrow-key rejection. Fresh toolbar defaults include the controls; existing saved customizations remain intact. Successful local document and same-page heading navigation records the previous source caret and acknowledged preview source-block position. External links do not enter local history. Missing/inaccessible targets are skipped without closing dirty tabs or recreating files. Folder changes clear session location history; refresh of the same folder retains it.

Return navigation reuses existing editor documents, clamps the caret to current buffer length and restores the preview after current-token acknowledgment. Tab/source changes cancel pending preview restoration, and its completion rechecks tab/token/source. Source navigation still works when the old browser page cannot provide a position. No file is saved by history, no Undo stack is replaced and no history is persisted across app sessions. Markdown's existing cross-file fragment/wiki resolution differences remain under separate approved link parity.

Native Markdown verification exercises actual toolbar Back, routed Alt+Right, independent preview/caret restore, dirty/Undo preservation, missing-target skips, forward branching and folder reset. Shared tests cover ordering, skipped candidates and borrowed Full collections; Full regression retains its link/history and missing-target tests. Physical input/focus/DPI and exact-candidate/human/Security acceptance remain separate, alongside ENH-276/282/287/302 and held299.

## November 1, 2026 — shared wiki-target choice and Markdown local links (ENH-307)

Axiom.Ui 0.21.0+31cad219bc70 owns the explicit wiki-target choice window, relative path labels, selection-dependent Open, Cancel and accessible list naming. Full's WikiTargetWindow is a minimal adapter; Full resolution, external-link scope and history policy remain host-owned.

Markdown derives the existing local resolver/reader/catalog pattern from Full source c869009, physically omitting classification/alias-store dependencies. Local wiki names use file stems, current first headings and existing document identity markers; explicit workspace-relative paths and exact heading anchors are supported. Duplicate names require the common picker. Heading text can resolve when unique; duplicate heading labels require an exact anchor. Incomplete discovery refuses to claim name/identity uniqueness. Resolution only reads files and overlays current unsaved structures; it never enrolls, indexes through CP, saves or creates a missing document.

Markdown relative links now honor decoded heading fragments against current target buffers. Missing headings require Open document or Cancel. A saved source inside the active folder uses that folder boundary; a saved source outside it uses its own parent as its standalone scope. An unsaved source can use explicit relative targets when a folder is open, without creating a placeholder source file; otherwise it receives location guidance. Same-document wiki fragments use the current acknowledged preview. Extensionless ordinary local targets retain the host's .md completion. Network, unsupported scheme/query, traversal, malformed URI, reparse and inaccessible targets are refused by existing link policy and the derived safe reader. The selected target is revalidated after choices; source/path/folder changes invalidate pending choices.

Successful local navigation reuses dirty target editors, positions the live source heading and schedules current-token preview restoration through ENH-306 history. External http/https/mailto confirmation stays separate. Markdown contains no classification metadata aliases or CP service dependency. Host domain services remain edition-owned; only the chooser is in the shared UI package.

Verification includes 17 native checks using rendered link routing, shared modal choices, dirty headings, stale-choice rejection, missing heading decisions, saved/unsaved/standalone scopes, history and external confirmation cancellation. Derived resolver cases cover URI decoding and rejected paths; a Windows junction fixture proves existing/missing linked targets are excluded before open-buffer overlays. Physical input/focus/DPI, large-folder latency, ENH-276/282/287/302, held299 and exact-candidate/human/Security gates remain separate.

## November 1, 2026 — shared outline and document structure (ENH-308)

Axiom.Ui 0.22.0+c02bd6fdbb79 supplies common heading rows with H1-H6 markers/indentation and a generic read-only structure browser. Hosts map kind/text/line/column/length/task state into common labels while retaining their original typed nodes. Selection enables Show source; Close returns no node. Full's StructureBrowserWindow remains a minimal typed adapter, so its existing source reconciliation and automation selectors remain valid. No CP or metadata workflow is executed by these controls.

Both current-document outlines use the common presentation. Full records the source used for its outline and refuses a selection after source changes until the list refreshes. Markdown records tab/source ownership, refreshes from current unsaved headings and returns keyboard focus to the attached editor TextArea. Host activation policies remain unchanged: Full uses its existing heading command/double-tap, Markdown its existing outline selection.

Markdown adds View/palette Document structure with headings, sections, tasks, links, code and tables. It resolves the selected node identity against the current buffer after the modal closes, selects the exact current span and refuses removed/ambiguous nodes or another active document. Ordinary edits can reconcile a stable node to its shifted current range. Browsing never saves source or replaces editor documents/Undo.

Markdown now keeps LiveStructure separate from the rendered Structure snapshot. Live parsing is cached per tab and reconciled only within the same logical document. Outline refresh can therefore use current text before browser rendering without making an old preview appear current. RenderPreview adopts that live structure only after invalidating its acknowledgment/token; current-preview actions continue to require matching rendered source and acknowledgment.

Native Markdown checks cover live-outline/old-preview separation, stale selection, nested heading focus, every node kind, exact task/code ranges, ordinary edits, removed nodes, changed tabs, Close and unchanged saved bytes/dirty/Undo. Shared headless cases cover row hierarchy, labels, typed selection and empty/Close behavior; Full adds a direct stale-current-outline regression. Physical input/screen reader/theme/DPI, large-document latency, ENH-276/282/287/302, held299 and exact-candidate/human/Security acceptance remain separate.

## November 1, 2026 — shared saved-Markdown content search (ENH-310)

Axiom.Ui 0.23.0+a48fdaf6318f supplies the common query/actions/status/results panel and typed path/excerpt/line rows. Enter submits a backed Search action; result Enter/double-tap invokes a backed Open match action. Unsupported Cancel/Close controls start hidden. Hosts own service calls, cancellation generations, availability and result navigation. Full replaces only local-search controls inside its existing discovery layout; other backed discovery tools remain outside the common panel. Existing Full native/test selectors now target the shared panel's owned query/results controls.

Full retains its saved-file search service and exact-current-buffer match checks, adding an explicit cancellation command marked as a cancellation control. Running state is cleared for empty/unavailable searches and completion; cancel invalidates the old generation and retains the query. Existing folder/refresh cancellation remains authoritative.

Markdown derives the local saved-Markdown search service as separate result/response/service files with no CP/index-management dependency. View > Search folder contents, Ctrl+Shift+F and the search tool button open the shared panel. Scanning runs off the UI thread with lifetime-linked cancellation; newer queries and folder changes invalidate older responses. Unreadable paths are disclosed. Query/results remain in the session when hidden or while Help temporarily occupies the tool pane. Close restores the outline preference and editor focus.

Opening a result validates the current folder/readable target, reuses dirty editor documents and selects only a still-matching source range. Changed working matches are disclosed without selecting unrelated text; missing targets do not recreate files. Search reads saved Markdown; unsaved draft text remains unchanged and is not silently saved or included as persisted search content.

Native Markdown verification exercises actual shared buttons and routed keys, case-insensitive/repeated matches, the saved-only contract, dirty-buffer navigation, changed/missing targets, cancellation, newer-query precedence, folder changes, Help/search pane retention, Close and unchanged bytes/Undo. Initial focus evidence showed Ctrl+Shift+F opened the panel but left keyboard focus in TextArea; the corrected host waits for layout before focusing Query, with native before/after evidence retained. Full's focused discovery layout/object-retention regression passes. Shared tests cover action gating and typed labels; domain tests cover exact locations, unreadable paths, empty queries and cancellation during a read. Physical input/screen reader/theme/DPI and large-folder latency remain separate acceptance gates, alongside ENH-276/282/287/302, held299 and exact-candidate/Security review.

## November 1, 2026 — shared compact density (ENH-311)

Axiom.Ui 0.24.0+9d4389055baf owns reversible workbench density: command-bar padding4/1 compact or6/3 normal, button padding3/5 with minimum28/30 targets, and tab font12/14. Both top/side toolbar roots are processed by the same helper. Editor font, source, selection, document identity and Undo are outside this visual operation.

WorkbenchSettingsWindow exposes a density field only when a host configures its backing. Full retains existing CompactWorkbench persistence, viewing command/exit behavior and Settings ordering through the common field/helper. Markdown adds a backward-compatible CompactWorkbench=false preference, View/palette compact toggle and the same staged Settings checkbox. Apply persists; Cancel retains the current choice. Toolbar relocation/customization reapplies the selected density without rewriting visibility/order preferences.

Shared tests cover both toolbar roots, reversible metrics, tab selection/collection retention and optional field configuration. Native Markdown checks exercise View/settings, persisted reload, actual top/side button geometry, staged Cancel/Apply, repeated toggles and unchanged caret/selection/dirty source/Undo/saved bytes. Existing Full personalization verification covers its retained density/storage and other view behavior through the shared helper. Physical input, font rendering, screen reader/theme/DPI and exact-candidate/human/Security acceptance remain separate, alongside ENH-276/282/287/302, held299 and queued ENH-309.

## November 1, 2026 — shared pane geometry and Markdown layout persistence (ENH-312)

Axiom.Ui 0.25.0+9eb88dd991a5 owns finite sidebar/tool/help width clamping, editor/preview split geometry and independent column snapshots. Full uses the same width calculations and snapshots while retaining its existing layout store, reading/view-mode policy and visibility handling. Snapshot constraints and GridLength units are preserved without aliasing active columns.

Markdown adds a validated, atomic layout.json store alongside editor.json. It retains navigator, outline, search and Help widths, the editor/preview fraction and primary search-pane visibility. Existing navigator/outline visibility remains in editor preferences. Missing layout data uses defaults; malformed/out-of-range data is rejected without rewriting it. Startup restores layout independently of document opening and search contents.

Splitter pointer release and Left/Right key release commit only the pane that was resized. Preferred dimensions are separate from effective widths, so window constraints and temporary Help do not overwrite the preferred navigator/tool sizes. Source/reading/split changes and tab activation retain the workbench ratio while inactive splitters are omitted. Outline and search have independent tool widths; Help is a temporary overlay with a retained width. Choosing outline brings that backed pane forward. Reset restores pane defaults/visibility and a half split while retaining editor mode, presentation preferences, documents and recovery state.

The owned two-process native probe verifies twelve resize/mode/tab/hide-show/Help/reset/source checks, then starts a separate executable process over the same isolated state for seven production-startup restoration checks. It explicitly cleans only its fixture drafts/session before restart. The second process restores widths, visibility and ratio, does not auto-reopen documents or search contents, and leaves saved Markdown unchanged. Its initial phase requires a fresh directory; restart requires passing phase-one evidence. Routed resize commits and actual geometry are automated; physical dragging/keyboard comfort/screen reader/theme/DPI remain human gates.

Shared tests cover hidden-pane geometry, finite fallbacks, split clamping and independent snapshots. Store tests cover defaults, atomic roundtrip without editor-preference changes, invalid-data preservation and rejected saves. Existing Full personalization verification covers retained view/reading/layout restoration through the common helpers. No CP backend, journaling implementation, app candidate or human acceptance is introduced; ENH-276/282/287/302, held299, queued309 and existing exact-candidate/Security gates remain separate.

## ENH-313 / UI-015 focused views

Axiom.Ui0.26.0+9d018cad86dd supplies WorkbenchViewBar (accessible exit and presentation page controls) and WorkbenchPreviewViewKeys (shared Escape/F11/task keyboard bridge). Full replaces its inline view bar and duplicate script, retaining WorkbenchViewMode, snapshots, domain commands and native-host navigation policy.

Markdown adds temporary FullScreen/Zen/Presentation modes. Effective visibility overlays the persisted pane and per-tab editor mode; transitions restore the window state, side toolbar, Help visibility and source scroll without rewriting editor.json/layout.json. Resize commits are suspended while focused; split synchronization is paused in source-only/preview-only modes and pending replies are invalidated on transitions. Escape/F11 route from native controls and Preview; preview actions require the current tab token and are checked again at dispatch. Opening Help/search/settings/main menu exposes those controls by exiting the temporary mode. Page actions require the acknowledged current preview token.

The isolated --focused-views-probe exercises actual window/control geometry, routed keys, native browser key/page events, source/caret/selection/dirty/Undo/saved bytes and unchanged preference files. Physical input, screen reader/DPI and exact-candidate acceptance remain separate; no CP integration or queued Journaling implementation is included.

## ENH-314 / UI-010 contextual file actions

Axiom.Ui0.27.0+d4446e372589 supplies WorkbenchActionRow: complete border/padding/action collapse, temporary suppression and a separately accessible toggle. Full replaces its inline Border and duplicate toggle/visibility updates while retaining its command/context, batch and persisted preference policy.

Markdown adds ShowWorkspaceActions=false to editor preferences and an always-top toggle outside customizable toolbar controls. Its row and context menu obtain the same host-owned WorkbenchCommand contributions for a captured workspace/node. Each command rechecks current root, target existence and busy/closing state before execution; file services retain boundary, conflict/dirty, confirmation and no-overwrite safeguards. A selection change does not retarget an existing button. Document-only actions are omitted for folders and root; no absent file clipboard, batch, export or Full-only capability is manufactured. The row names its target, refreshes on selection/folder/command state, uses the shared palette and restores the user's choice after focused views.

The isolated --file-actions-probe verifies root/document/folder contributions, captured Open/Rename target, rename cancellation, dirty duplication refusal, stale/missing targets, persistence, actual zero-height collapse, focused-mode restoration and retained source/caret/selection/Undo/saved bytes. Physical pointer, clipboard/Explorer, DPI and exact-candidate acceptance remain separate.

## ENH-315 / UI-016 registered tool rail

Axiom.Ui0.28.1+f86dd8035c95 owns scrollable WorkbenchToolRail and typed WorkbenchToolAction descriptors. Only registered actions produce controls; availability is checked at refresh and activation, IDs are unique, invalid replacement retains the existing list and removed controls cannot activate stale descriptors. Accessible button names/help text, minimum hit targets and scrolling support short rails. Hosts remove the reserved column for an empty rail.

Full registers its existing Search, Outline, Metadata, Relationships, Classification, Backlinks, lazy Git, offline Help and reset actions. Panel factories/services, persistence and domain policy remain Full-owned; this change does not execute held CP workflows. Markdown registers only its actual outline, folder content search, offline Help and pane reset through existing command wrappers. Module panels remain host-owned, and no Git dialog, metadata, classification or CP service is represented as a missing Markdown panel.

The isolated tool-rail probe exercises registered panel activation/replacement, live busy rejection, focus/scrolling with an85-pixel rail, minimum actual button bounds, empty-rail zero-column geometry, registration restore, reset/focused-mode behavior and retained source/caret/selection/dirty/Undo/saved bytes. Full's bounded personalization probe additionally verifies its registered Outline/Search/Help/Reset controls without invoking other modules.

ENH-316 separately captures unknown probe arguments falling through to normal startup. The initial misspelled --tool-rails-probe timed out outside isolated mode; its owned process was stopped, and no startup document argument was supplied. Normal session/recovery metadata may have been created; no user-state rollback was attempted. The corrected rail launcher supplies its exact flag and an isolated child state root independently, restoring its parent environment. General CLI rejection remains unimplemented. Initial UI0.28.0 is retained;0.28.1 corrects wrapped signature/test formatting without changing rail behavior. Physical keyboard, screen reader/DPI and exact-candidate acceptance remain separate.

## ENH-317 / UI-040 saved-tab folder moves

Axiom.Ui0.29.0+0074f25eab97 shares FindSession for owned, open source tabs and reuses that check for tab reordering. Full's existing folder-drop path consumes this lookup while retaining its ReviewedWorkspaceMove, relative-reference review and ENH-240 human gate. Markdown captures workspace root and source path in TabFolderDragContext; source-path/root changes, closed tabs, foreign/expired tokens and busy/closing state cannot retarget a folder drop. Tab reorder remains separate. Folder feedback/auto-scroll use the owned source session and clear at session end.

SavedDocumentMoveService owns read-only target validation, streamed SHA-256 review, cancellation and revalidation immediately before non-overwriting File.Move. It rejects missing/non-Markdown/version-control/state sources, existing or missing-parent/outside/linked destinations and linked ancestors. The UI additionally requires a clean conflict-free source matching its saved text/write time, confirms exact paths and rechecks captured context before commit. It never saves editor text or repairs relative links. After a successful move the existing editor document, caret/selection, Undo/Redo, encoding and per-tab mode remain intact; path/identity/recents/tab-order metadata and watches follow the destination. Unrelated dirty tabs and active selection remain independent. A post-move metadata refresh failure reports the moved destination while retaining its open buffer/new path.

The isolated --tab-folder-probe exercises production move/confirmation/cancellation over owned files, unsaved/dirty/conflict/stale-context/collision refusal, exact BOM/CRLF/link bytes, stable editor documents/caret/selection/Redo/encoding/mode/order and unchanged unrelated active dirty buffers. Physical drag gestures and DPI/screen reader remain human gates. Service tests additionally cover source changes after review, late collisions, cancellation, traversal/reserved paths, forbidden state and junction ancestors. The initial expanded junction fixture exposed Windows PowerShell's nonempty junction-removal failure; cleanup now checks ownership/reparse status and removes only the junction via Directory.Delete(...,false), with the failed TRX retained. General CLI rejection ENH-316 remains separate; the new launcher supplies isolated child state independently of its exact selector flag.

## ENH-320 tab-order persistence prerequisite

The UI-041 native happy path exposed TabOrderStore's160-character DraftKey limit: ordinary saved-file paths generated171/179-character file: keys and caused a metadata failure after the first recycle. ENH-318 correctly reported one completed target and left the next untouched; its independent helper restored only the recycled fixture and verified both originals. ENH-320 is a separate bounded blocking prerequisite to finish that approved verification, rather than an unrelated feature expansion. ENH-318 remains In Progress until its native and regression checks finish.

Format1 and the existing32767-character path/1024-entry limits remain. Path-derived keys now allow32772 characters (the path plus file: prefix). Save checks serialized UTF-8 size against the existing1MiB load bound before creating/replacing the file, preserving the prior loadable order on oversized input. Red-first coverage reproduces three failures and then passes all nine new/existing focused checks; invalid duplicates/formats/paths and excessive keys remain rejected. No document file is read or rewritten, no auto-reopen is added, and no candidate/human acceptance is inferred.

## ENH-318 / UI-041 shared multi-selection and backed batch actions

Axiom.Ui 0.30.0+ef9dcbb8621c owns generic tree selection input and the batch-action catalog. Both hosts consume the same Ctrl+Space toggle, Shift+Up/Down range handling and context-target rules. Hosts supply eligibility and availability, and register only actions with backing functionality. Full retains its existing batch policies, reference repair and optional Rename/Export handlers; Markdown registers Open, Move and Windows Recycle only.

Markdown captures the workspace and selected targets when constructing contextual actions. Selected descendants of selected folders count once. Mutations require affected saved buffers to be clean, conflict-free and current on disk. The service reviews every target, destination and content fingerprint before writing, rejects linked/version-control/state paths and collisions, then revalidates before each operation. Completed operations are recorded before metadata reconciliation: a later failure reports exact completed destinations and remaining sources without claiming rollback. Moved buffers retain their editor document, selection, Undo/Redo and reading mode; tab-order, identity and recent paths follow the move. Recycle closes only affected clean tabs. Folder contents include descendants hidden by filtering; relative links remain as written.

Native verification uses a fresh isolated workspace/state, registered commands and routed selection keys. Its two uniquely named Recycle fixtures are restored from Windows Recycle Bin by exact original directory/name and verified against backup hashes. An injected owned metadata failure verifies partial completion and retained buffers. Physical pointer/picker, screen reader/DPI, existing candidate reviews and human acceptance remain separate. ENH-320 repairs the independently committed blocking long-key prerequisite; ENH-319 decoding and ENH-316 unknown CLI arguments remain separate captured work.

## ENH-322 / UI-042 saved-item transfer and Explorer presentation

Axiom.Ui0.31.1+ba57b3dc453a shares explicit WorkbenchFileTransferActions command identities/titles and WorkbenchWindowsExplorer. The latter is a presentation-only Windows shell adapter, extracted from Full's existing PIDL implementation; COM initialization and release remain scoped to its STA worker. It accepts an existing absolute file/folder and uses shell item identifiers rather than parsing /select command-line text, handling spaces/commas identically in both hosts. Hosts retain workspace context/path authorization and register Windows actions only when backed. Win32/COM function names retain platform spelling as an interop exception. No domain/state/native WebView dependency enters Axiom.Ui.

MarkdownSavedClipboard is an edition-owned bounded saved-content service: at most1024 nested file/folder entries and64MiB; opaque immutable-to-consumers snapshots survive later source changes. The host replaces its prior snapshot only after a successful capture. UTF-8 Markdown is validated strictly for this new copy workflow, and each paste reassigns existing canonical identities while preserving BOM/line endings and other bytes; attachments and empty folders are retained. Existing global read/save decoding ENH-319 is not repaired. State, VCS and linked paths are refused. Paste reviews an explicit new destination and stages only in a unique owned directory, revalidates then commits with a nonoverwriting move; cancellation/failure cleans only owned staging. Original files and dirty buffers are never saved or retargeted. Links remain as written, including identity links that may still point to originals; Full retains its independent copy/reference policies.

Copy saved item/Paste saved item use Axiom's in-memory snapshot, not the OS file-drop clipboard. Copy path is a separate OS text-clipboard action. Context/action-row/tab contributions share the descriptors; Paste remains visible but unavailable before Copy. Windows root reveal is backed separately. The isolated native helper executes actual registered Copy/Paste and shell actions, observes exact selected shell paths for file/folder/workspace, and closes only newly observed windows for owned fixture parents. It leaves the user's clipboard content untouched; actual OS text clipboard review remains a human gate. Initial native reveal was unavailable while background work was busy; the helper now awaits host availability rather than bypassing it.

## ENH-323 / UI-043 lazy nested headings in workspace files

Axiom.Ui0.32.0+75e34dad6082 shares generic WorkbenchHeadingTree H1-H6 construction: source order, skipped levels, sibling and ancestor boundaries. Both hosts provide their own parsed entries and node factories; Full retains its existing lazy reader, fingerprints and navigation policy. Markdown's WorkspaceTreeNode now supports observable heading/placeholder children, expansion callbacks, a source fingerprint and explicit filesystem/folder eligibility. File mutation and drag/drop selectors exclude headings and placeholders; heading context resolves to its containing document.

Markdown adds a placeholder to each document without opening/parsing every workspace file. Expanding a document queues a serialized lazy read through MarkdownLinkTargetReader, or uses the existing live unsaved tab structure. Filename filtering expands folders, not all matching document outlines. Root/generation/node identity guards reject queued reads after a refresh/workspace change; linked or unreadable files show a retry placeholder. Current expanded documents refresh from live structure when preview updates. Document and heading collapse choices survive same-workspace refresh; repeated labels use level/text/occurrence keys. Root replacement clears that cache.

Navigation revalidates the current working source: matching fingerprints permit exact offsets; changed text permits a uniquely matching level/text only. Missing/ambiguous headings refuse stale offsets and request a refreshed selection. Routed Enter/double activation reuses open dirty tabs, sets caret/preview through existing location guards and records a history departure without editing/saving source or clearing Undo. Accessible labels include heading level, source line and text. Headings are not file Move/Recycle/Copy targets or drop folders.

Owned native verification exercises actual expansion, H1-H6/fenced-code exclusion, routed Enter, stale unique/duplicate handling, collapse persistence, dirty/Undo/saved bytes, file-operation exclusion and queued root replacement. The first helper retained a node before deferred filter events rebuilt the tree; it now waits for those events before selecting the current node. A local edit-script encoding error temporarily truncated Discovery.cs; it was restored from the exact committed baseline and the known edits reapplied with explicit UTF-8. Builds and native verification pass after restoration; no user edits were present in that Markdown file. Physical pointer/keyboard, screen reader/DPI and human acceptance remain separate.

## ENH-324 / UI-048 grouped editor context and captured selection

Axiom.Ui0.33.2+e4c518cd364a owns WorkbenchEditorContextMenu and WorkbenchEditorContextSession. Both hosts consume the same applicable History, Clipboard, Format, Paragraph, Lists and Insert groups, with Search only when its command is registered. Missing commands and empty groups are omitted; registered unavailable actions retain host reasons. Full spelling contributions and identity/rectangle mutation policy remain host-owned. Markdown's previously flat menu now uses those groups. Existing interaction verification resolves Undo inside History rather than assuming a root item.

The shared session captures the actual TextDocument/version, Selection object (including rectangles), and caret. Hosts separately provide current-target validity and temporary execution guards: stale tabs/documents/versions refuse actions; busy operations block execution without discarding unchanged dismissal state for a current target. An action restores captured selection before invoking its original host handler and rechecks host availability. Executed Select all retains its result; canceled menus return focus/selection after popup focus handling, focusing before restoring caret/selection. Pointer context preserves a hit inside actual selection segments and relocates an outside hit. Keyboard context retains host key-release routing.

Five focused shared tests cover captured execution, stale text/Undo/host targets, rectangular dismissal, capability pruning/disabled reasons, and busy execution versus dismissal. Native Markdown verifies real grouped menu opening, pointer-position routing, keyboard release, formatting+one Undo, stale source/tab refusal, rectangle/focus and saved/dirty invariants without changing the user's clipboard. Full's bounded personalization probe adds five context checks, including an actual owned native right-click, without entering metadata/classification/CP workflows.

Initial native rectangle failures were probe setup errors: after switching tabs the editor had not been focused, so its programmatic popup closed before the test deliberately collapsed selection. The corrected fixture focuses the returning editor, supplies a valid caret inside the rectangle and checks that the menu stays open until explicit dismissal. The installed AvaloniaEdit12.0.0 repository commit86fdebec4cff7affb0e14c7885df71d28edce777 enforces caret-within-selection on its dispatcher (TextArea.cs, EnsureSelectionValid); this fixture invariant is distinct from general rectangular editing acceptance. Source: https://github.com/AvaloniaUI/AvaloniaEdit/blob/86fdebec4cff7affb0e14c7885df71d28edce777/src/AvaloniaEdit/Editing/TextArea.cs . Earlier packages0.33.0/.1 and failed evidence remain retained. A diagnostic run manually called ReturnFocus and is not acceptance evidence; final native checks use only the normal menu lifecycle. Temporary reflection/stack/tag instrumentation was removed. No ENH-219/276 or broad physical input acceptance is inferred.

## ENH-325 / owned imported-image Save As prerequisite

A real DocumentService/FileDocumentStore/EditorStateStore regression reproduced a missing asset after saving an imported image document into another folder. This bounded Markdown-only prerequisite carries original location through optional IDocumentSaveAsFileStore; stores without that capability retain their existing WriteAsync contract. The app's extraction-enabled file store prepares embedded images as before and, on cross-folder Save As, snapshots only canonical axiom-import-image definitions pointing beneath the original document's generated imported-assets folder. Same-folder Save As reuses existing assets; ordinary handwritten links and fenced examples remain as written.

ImportedImageDefinitionReader owns bounded decoding/local resolution, ancestor/link validation, canonical owned-path checks, SHA-256 identity verification and image header/dimension validation. It refuses changed/escaping/missing ownership references instead of replacing a destination or discarding a draft. Image limits remain2MiB each, with the existing import contract's4MiB aggregate now enforced during save preparation too. ImportedImageSavePreparation owns unique destination assets and source-definition replacements, preserves line endings, cleans only its owned preparation on failure/cancellation and retains files after the Markdown commit. Originals are never moved or rewritten. No remote resource is fetched. Save continues to be deliberate; preparation does not change a session's path/text before success.

The red case fails on a missing destination asset, then focused real-store coverage verifies cross-folder copies/original preservation, three escaping/remote/absolute ownership paths, changed hashes, canceled writes, same-folder reuse, ordinary/fenced references and shared images with CRLF. This does not change Full's backend or the shared UI component, repair global decoding ENH-319, or accept native Save caret/Undo ENH-276. Rich paste/image controls remain the following approved work; none are advertised by this prerequisite alone.

ENH-326 adds Markdown image actions backed by bounded local image and bitmap snapshots. The common image picker provides presentation; Markdown owns validation, policy, draft insertion and asset persistence. The draft retains image data until an explicit Save, and cross-folder Save As copies owned assets. Existing changed references require confirmation before refresh. An owned native probe exercises insertion, Undo, cancellation, a pending operation across tabs and a bitmap fixture saved to two folders. Physical picker and clipboard behavior and human acceptance remain separate. Cross-edition regression and final review remain in progress.
# Shared offline spelling (ENH-332 / UI-057)

Both editions consume Axiom.Spelling 0.1.0+3de5ee9 and Axiom.Ui 0.37.3+081e0377f5d5. The former owns offline English checking and packaged dictionary notices; the latter owns spelling underlines, settings fields and suggestion menus. Each host supplies prose ranges, personal words and safe edit callbacks. Markdown checks tabs independently with cancellation and version guards, preserves Undo for suggestions, and validates staged dictionary edits before applying them. Full retains its existing storage and ignore policy. Physical input, accessibility and exact-candidate acceptance remain separate checks.
# Shared operation feedback (ENH-333 / UI-090)

WorkbenchOperationMessage and WorkbenchOperationProgress provide common message, details, dismissal, progress and optional cancellation presentation. Hosts supply operation state and actions. Full retains its existing export and workspace-loading controls and command bindings; Markdown contributes an indeterminate activity for general operations and a separately cancellable activity for saved-file search. Markdown retains failure text until dismissal and restores later informational status afterwards. Exact-candidate physical and accessibility acceptance remains separate.
# Shared update presentation (ENH-334 / UI-088)

WorkbenchUpdateProgressWindow and WorkbenchUpdateSettingsWindow provide immediate progress, backed cancellation and staged channel/automatic-check choices. The hosts supply all update operations and persist their own preferences; Markdown uses its existing Axiom-Markdown feed, while Full uses its own feed. Markdown guards late progress and canceled results and rechecks current preferences before applying. Update-enabled installed candidates, Security review and human acceptance remain separate.
# Shared find and replace (ENH-335 / UI-049)

WorkbenchFindReplaceWindow shares the dialog, case-insensitive selection, wrap feedback and replacement behavior across editions. Hosts provide active-document guards; Full also validates its canonical identity and rectangular selection before mutation. Both expose the shared action through editor commands, with Ctrl+F and Ctrl+H routed for the editor. Changed-document dialogs refuse further edits; one Undo restores Replace all.
# Shared preview task requests (ENH-336 / UI-065)

WorkbenchPreviewTaskRequest validates the common task-link scheme, host, token, offset and checked state. Each edition retains its own parsed structure, current-source guard and editor mutation policy. Full and Markdown reject replayed or malformed links; successful changes remain unsaved and can be undone. The separate ENH-337 tracks intermittent Markdown preview-at-caret positioning evidence.
# Shared HTML and DOCX import presentation (ENH-338 / UI-080)

WorkbenchImportProgressWindow and WorkbenchImportPreviewWindow share progress, cancel, warning review and the bounded read-only preview. Conversion and policy remain host-owned. Both editions preserve source files and create an unsaved result only after review; Markdown protects the draft before adding its tab. The full converted text, including supported image snapshots, remains available beyond the preview limit. PDF and OCR remain deferred.

# Shared menu keyboard access (UI-005)

Axiom.Ui 0.46.0 adds WorkbenchMenuKeyboard, which routes Alt-alone, F10 and section accelerators from the current composed MenuFlyout. It recalculates available groups at each key action, so an absent edition/module section has no accelerator. Markdown and Full use the same router; each host retains its menu focus and mode-exit handling. Shift+F10 remains reserved for contextual menus. Package and consumer evidence is in the shared UI inventory checkpoint; physical Alt input and Escape/focus acceptance remain separate.

# Shared toolbar keyboard focus (UI-008)

Axiom.Ui 0.47.0 adds a visible focus border to shared toolbar icon buttons. Both themes and both edition hosts consume the same WorkbenchStyles rule; hosts retain command registration, availability, tooltips and toolbar composition.

# Shared document details surface (UI-032)

Axiom.Ui 0.48.0 provides the scrollable, selectable, read-only `WorkbenchDocumentDetailsWindow`. Both hosts supply their own details and active-document availability; the shared component owns only presentation and accessible control names. It does not save or mutate documents.

# Shared external-change comparison (UI-030)

Axiom.Ui 0.49.0 provides `WorkbenchExternalChangeWindow` and the typed `WorkbenchExternalChangeChoice`. Both hosts supply the local and disk snapshots and map the selected choice to their existing document/recovery services. Clean external updates still reload automatically. Dirty conflicts preserve both snapshots; Use my edits updates the known disk baseline before a deliberate Save, Reload disk version adopts disk content, and Keep editing leaves Save blocked. The shared window owns comparison presentation and choice labels; file watching, conflict detection, saving, draft cleanup and host policies remain in each edition.

# Per-document view modes share semantics and pane geometry — UI-031

Axiom.Ui 0.50.0 defines `WorkbenchDocumentViewMode` (`Split`, `EditorOnly`, `PreviewOnly`) and applies shared pane geometry through `WorkbenchPaneGeometry.ApplyDocumentView`. Full Axiom uses its backed per-tab Split/PreviewOnly Read/Edit button; Markdown uses its backed per-tab three-mode selector. Host tab state, focus, selection, scroll and policy stay host-owned. Consumer suites pass in both hosts; the isolated Markdown pane-layout probe verifies mode changes, retained scroll/selection and the split ratio across tab changes and process restart. Physical interaction and human visual/accessibility review remain separate.

## UI-093 Markdown offline walkthrough

The shared Help browser adds Guided walkthrough only when the host supplies it. Markdown packages its own captioned `Walkthrough/index.html` and opens it in the default browser, keeping edition-specific steps out of Axiom.Ui. The walkthrough uses local HTML, CSS and JavaScript only, has no automatic playback, and leaves every step readable when scripting is unavailable.

## UI-094 Markdown diagnostics and local data

Markdown registers Diagnostics and local data through its Help command source and presents the report in Axiom.Ui 0.52.0's shared read-only details window. The host provider reports build/runtime/architecture and local path/file metadata. It does not inspect document content, log contents, credentials or database contents; collecting the report does not modify local state.

## Markdown 0.3.1 View composition and direct-action labels

The Markdown host organizes its backed View commands into six nested groups and overrides the shared editor context menu's immediate Paste image label with a matching visible/accessibility name. No shared component package or Full Axiom source changes in this host-specific follow-up. Command IDs and capability/policy behavior remain unchanged. See [the UAT follow-up record](MarkdownUatFollowUp.md) for the full menu map and remaining human checks.

## Recycled outline rows and Markdown Save retention

The shared outline template renders a recycled null item as an empty row before reading its label. Markdown's Save and Save As paths keep the existing editor document when its text already matches the saved session, preserving caret, selection and Undo; the native review probe covers explicit Save followed by Undo. Candidate 0.2.1 predates the null guard and remains retained with its reported crash.
