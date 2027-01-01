# Design decisions

## UI-093/UI-094: keep walkthrough content and diagnostic facts with the host

The shared Help browser renders its walkthrough action only when a host supplies one. Markdown owns a static offline walkthrough asset and launches it through the operating system's default browser. Markdown also owns the read-only diagnostics data provider, while Axiom.Ui supplies the titled details window. The provider reports only build/runtime and local file metadata; it does not read document, log or database contents.

## Exact outline recovery follows the current shared package

The Markdown 0.2.1 candidate is retained with its observed outline template failure. Current builds use the shared `WorkbenchOutlinePresentation`, whose item template checks for a null recycled heading before reading its label. A new candidate must be built and reviewed under a distinct identity; the retained package and its evidence are not rewritten.

## ENH-339: shared plain-template presentation with host-owned document policy

Use one Axiom.Ui review window and one Axiom.Templates source/expansion component for both editions. The shared UI receives the host's title expansion callback and never opens files, creates sessions or persists recovery. Each edition selects and reads a bounded local Markdown source, strips a recognized first-line identity during expansion, confirms the preview, verifies ordinary-document identity state and protects its unsaved draft before showing a tab. Full's named workspace creation remains its separate existing operation; its enrollment and write semantics are unchanged.

## Shared fenced-code coloring

ENH-331 shares fence-offset mapping and light/dark editor coloring while each host retains its structure parser and tokenizer. Markdown owns a colorizer per tab, clears stale tokens on edits and refreshes on its existing editor timer without requiring a ready preview. Coloring is presentation only and never changes document text or Undo history.

## Reviewed clipboard conversion

ENH-329/330 uses the common review window and Axiom.Clipboard conversion assembly in both editions. Host backends supply the existing Markdown renderer; Markdown checks import policy before and after conversion. The review captures available formats, defaults to Cancel, rejects a changed document or selection and uses its captured data after confirmation. HTML conversion does not read image sources, and unsafe or relative links are omitted with warnings. Image storage remains edition-owned. Ben's physical 0.3.3 check found screenshot/bitmap and ordinary text paste worked; Explorer-copied image files silently did nothing. The 0.3.4 Markdown shortcut now checks one local image file before bitmap and falls back to ordinary text when neither exists. It snapshots and validates the file before the guarded draft insertion; physical Explorer-file retest remains open.

## Markdown 0.3.1 UAT follow-up

See [MarkdownUatFollowUp.md](MarkdownUatFollowUp.md) for the exact behavior and review boundary. Atomic file replacement is distinguished from a user rename after a short watcher settle interval. Workspace file activation occurs on a same-row click release; a filename double-tap preserves the outline's expansion state, while its disclosure toggle remains separate. Ctrl+V uses the existing guarded bitmap insertion when supported and otherwise falls through to text paste; unsaved image data remains in the recoverable draft until Save extracts it to an owned asset. The host groups its existing View commands without changing registrations or capability policy, and removes dialog ellipses from immediate image-paste/search actions. The shared Axiom.Ui package and Full Axiom source are unchanged in this host-specific follow-up.

## Markdown workspace and file-action presentation

See [MarkdownUiFollowUp.md](MarkdownUiFollowUp.md) for AXIOM-IN-064 / ENH-341–344. Existing command IDs and saved toolbar selections remain authoritative, while presentation places only app/workspace actions in top chrome. File-menu contributions are composed once for Workspace Files, saved tabs and native Preview; the latter uses WebView2's host context-menu event with the browser default handled. Tab-only controls follow in a separate section. The host retains path, workspace, dirty-source and policy guards, while the shared Axiom.Ui package and Full Axiom remain unchanged.

## Shared image picker and edition-owned image handling

ENH-326 shares picker presentation while each edition retains its own image policy and storage semantics. Markdown validates bounded raster snapshots with the graphics decoder, keeps them in the recoverable draft and creates owned companion files on Save. A changed owned reference requires confirmation before all its uses are refreshed; cross-folder Save As retains original assets. Physical picker and clipboard acceptance remain human review items.

## Transactional shared settings and host-owned content

ENH-285 uses one shell/body composition and one settings dialog/common field set in both hosts. UI values are a small host-neutral record; host callbacks validate/map them to existing preference types, so the shared component still references Avalonia only. Optional host fields/Help are contributed only where supported. Nested toolbar edits stay in the parent dialog's draft until parent Apply; Cancel never invokes the host apply callback. Font bounds and existing Reset semantics remain host-specific compatibility rules. [Current implementation and evidence](SharedUiFoundation.md).

## Shared chrome/styles and contributed toolbar controls

ENH-284 moves the title-bar regions, caption actions/native roles, compact/system fallback, command-strip control and command/caption styles into Axiom.Ui 0.2.0. Both hosts use the same toolbar layout and customization dialog, with host-supplied command definitions and storage adapters. The UI package references no Core/infrastructure model; full Axiom keeps its existing domain types and Markdown adds backward-compatible toolbar preferences. The mandatory menu and independent service/policy guards remain available. This extends the shared source beyond icons without copying a second customization UI. [Evidence and remaining extraction](SharedUiFoundation.md).

## One shared UI implementation with pinned consumers

ENH-280 starts `Axiom.Ui` here. Both applications consume the same immutable exact-version package from repository-local feeds; component tests build source directly. Hosts supply capabilities, availability/policy and callbacks; the library owns reusable menu/icon behavior and contains no excluded services. This avoids sibling-checkout build dependencies and application build properties recompiling the shared DLL. [Ownership, provenance and remaining extraction](SharedUiFoundation.md).

## Separate product and explicit optional capabilities

Axiom Markdown has fresh repository history, its own application identity/state/update target, and physically selected source. CP, AI, semantic/classification/relationship and management features are excluded. Updates/downloads, conversion, Git and terminal remain available with local settings and fixed machine-policy denials. Terminal policy is an application gate, not an operating-system sandbox.

## Sanitized preview with informed remote access

Raw HTML passes through the DOM allowlist. Changes produce a visible notice and inspectable details without rewriting Markdown. Mermaid is bundled locally. Browser requests are blocked; approved remote images are fetched through a bounded application path after a document-session warning. Source editor links require deliberate navigation. Security review remains required before team distribution.

## Standards alignment and UI ownership

ENH-272 separates complete types and gives the window coordinator named responsibility files. Private native/test helpers retain containing partial wrappers to avoid widening accessibility. WebView2 hardening is extracted into PreviewBrowserPolicy. Partial UI organization is not claimed to eliminate the shared UI coordinator; cross-file state remains owned by that window.

FeatureAccess is initialized at startup with a policy provider and has process-wide lifetime. This keeps direct service checks consistent with the UI and avoids adding a container across the inherited services. Tests that replace this provider run without parallel interference. A future multi-policy, multi-host application would require instance-scoped policy injection.

## Exact candidate evidence

Source is committed before packaging. Informational versions include that source commit; payload and release hashes bind review evidence to the package. Later documentation commits do not change the binary identity. Retained candidates are not overwritten or silently accepted. Installed update/signing and representative human checks are independent of automated tests.

## Original Axiom is the presentation reference

ENH-273 adapts the original compact command bar, theme palette, menu treatments, tab chrome, navigator and outline/status layout to the smaller Markdown shell. Visual resources and focused UI responsibility files are reused/adapted without importing the full application's management shell. Appearance preferences have backward-compatible defaults and remain separate from Security policy; sanitization warnings retain a dedicated visible surface. See OriginalAxiomPresentation.md for the exact mapping and limits.

## Retained-scope interaction restoration

ENH-274 groups existing commands under one hamburger and restores focused editor/explorer context actions. All explorer move entry points share a narrow filesystem service and affected-document gate; no full management/mutation dependency is introduced. Dirty/conflicted documents block moves, and relative references are explicitly retained rather than automatically rewritten. Caption glyphs use measured centered vectors. See ContextMenusAndExplorerMoves.md for responsibilities, guards and verification limits.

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

Markdown embeds docs/USER-GUIDE.md directly as its own assembly resource. Its retained export/parser backend supplies offline body search; the small HelpSearchService follows the original Full implementation without bringing Full-only services into the edition. Help > Offline User Guide and F1 open a nonmodal embedded right pane; navigator focus selects filename-filter guidance, editor focus selects Documents. Close restores the prior outline layout and editor focus. Resize is session-only and bounded to leave editor space. Settings and Recent documents expose applicable Help in windows owned by their modal dialog. Markdown supplies its own packaged walkthrough to the shared optional Help action and registers host-owned diagnostics through the shared read-only details window.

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

## ENH-313 focused-view presentation boundary

Use shared accessible exit/page controls and preview key script while keeping each host's mode restoration and token policy local. Markdown computes temporary effective layout over persisted pane/per-tab choices; entering/exiting does not save preferences or edit document buffers. Full retains its existing snapshot behavior. Physical input and exact-candidate acceptance remain separate.

## ENH-314 contextual row command ownership

Share action-row collapse/toggle presentation; host commands retain file context and safeguards. Markdown's row and context menu consume one captured contribution list rather than duplicating action definitions. Recheck root/target/busy state at execution, preserve captured targets and keep file services responsible for dirty/conflict, path and confirmation rules.

## ENH-315 tool rail registration boundary

Share scrollable registered tool presentation and live availability; keep panel factories, lazy services, mode/persistence and failure policy with edition hosts. Markdown registers its actual right-pane tools plus reset, and Full retains its existing module list. Omit an empty rail column and reject stale removed contributions; native probes must provide isolated child state independently of their selector flags. General unknown CLI rejection is captured separately as ENH-316.

## ENH-317 saved-tab move boundary

Share owned/open drag-session validation and keep file policy in edition hosts. Markdown reviews the saved file's hash, confirms exact paths and performs a non-overwriting byte-preserving move; it updates the session path without replacing the editor document or saving source. Preserve relative links as written and report that limit explicitly. Full retains its reference-repair/reconciliation service; no Full-only management browser is imported. Physical gesture acceptance and exact-candidate review remain separate.

## ENH-320 bounded path-derived tab keys

A file: key derives from the entire supported saved path; its bound must include the path plus prefix rather than a short generic identifier limit. Preserve metadata format1 and the1MiB load limit, and reject an oversized serialized save before replacing prior state. Keep this repair as a separately committed blocking prerequisite to UI-041, with failed/native and red/green evidence retained.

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
# Shared offline spelling

ENH-332 shares the offline English dictionary and checking engine in Axiom.Spelling 0.1.0+3de5ee9 and shares underline, settings and suggestion-menu presentation in Axiom.Ui 0.37.3+081e0377f5d5. Hosts retain Markdown prose parsing, preference storage, document identity and edit policy. Markdown checks each tab asynchronously, cancels obsolete work and validates document version before presenting results; ignored words are scoped to the tab and personal words persist only after successful validation. Full preserves its existing session-ignore and settings behavior. The shared dictionary's licenses travel with the package.
# Shared operation feedback

ENH-333 uses shared operation message and progress controls while hosts retain control of operation lifetimes and cancellation. Markdown keeps failure details until dismissed even when later information arrives, and exposes a footer cancel action for its existing cancellable saved-file search. Full adopts the shared layout for its existing export and workspace-loading controls, preserving their command bindings and concurrent activity regions. Generic Markdown operations show indeterminate progress without a cancel action when no cancellation callback is available.
# Shared update presentation

ENH-334 shares the progress and staged update-settings windows while each edition retains its own updater, installed identity, feed, policy and restart safeguards. Markdown now loads and saves its existing edition-local automatic-check and channel preferences, applies the current preferences when restarting, and prevents a canceled late result from becoming ready. Full retains its own updater and preference store. Portable builds and installed-update acceptance remain distinct.
# Shared find and replace

ENH-335 uses WorkbenchFindReplaceWindow with a captured editor document, version and host context. Find reports no match and wrapping; replacements stay in the current unsaved buffer and Replace all is one Undo action. A changed document or host context invalidates the dialog. Full additionally rejects replacements that change its canonical document identity or protected rectangular selection; Markdown retains its own tab and draft checks.
# Shared preview task requests

ENH-336 centralizes task-link parsing in WorkbenchPreviewTaskRequest. Both hosts require the expected render token, exact toggle host, valid checked state and offset, with no query or fragment; host parsers still confirm the rendered source and task marker before editing. Markdown invalidates the old token immediately after a successful edit, as Full already did. The edit remains in the current buffer and supports Undo.
# Shared document import presentation

ENH-338 shares conversion-progress cancellation and bounded read-only Markdown/warning review in Axiom.Ui. Hosts supply their own HTML/DOCX converter, feature policy and document state. Markdown protects an accepted converted draft before adding its tab and rechecks import policy before publishing it; Full retains its existing protection and session safeguards. The shared preview truncates display only and opening uses the complete converted text. PDF/OCR remains deferred.
## Workspace pins remain per-edition local navigation state

Workspace pin actions share a stable command ID and Pin/Unpin label helper in Axiom.Ui. Each host owns its storage and path policy. Markdown stores workspace-root and relative Markdown paths in its existing app-state database, and the Core service rejects paths outside the selected workspace or non-Markdown targets. The file navigator shows pinned aliases above ordinary tree entries; removing or moving a saved file leaves a stale alias that can still be unpinned. Pins never create document identity, enrollment or workspace catalog records.

## Capability-filtered toolbar choices — UI-098

Axiom.Ui 0.45.0 makes toolbar customization consume the same registered command source used for action binding. The dialog offers only commands supplied by the host; policy-disabled commands remain available as choices with their disabled explanation. Previously saved IDs that the current host does not supply are preserved when visible choices are applied, so an edition or module returning later does not erase the preference. Full adapts its domain dispatcher; Markdown supplies its shared registry. Hosts keep persistence and command policy.

## Menu accelerators follow registered UI groups

Shared menu-key logic derives accelerators from the groups composed for the current edition and checks the live menu at each key event. This keeps keyboard access aligned with capability-driven menu visibility while leaving host focus and edition behavior with the host. Alt-alone and F10 focus the menu control; Alt plus an available section key opens that group. Shift+F10 remains owned by context-menu routing.

## Toolbar icons expose keyboard focus in the shared style

Axiom.Ui 0.47.0 gives `Button.toolbar-icon:focus-visible` the same accent border in both editions. Keeping the state in WorkbenchStyles preserves one keyboard-focus treatment across hosts and themes; command availability and tooltip behavior remain host contributions.

## Document details share presentation and keep policy in the host

Axiom.Ui 0.48.0 provides one scrollable, selectable, read-only document-details window. Each edition supplies its own metadata and recovery text and registers the command only through its existing host command path. The shared window does not read or mutate document state.

## External-change comparison shares presentation and choice vocabulary

Axiom.Ui 0.49.0 presents the local and disk snapshots in one side-by-side comparison and returns a typed choice. Hosts retain conflict detection, file monitoring, reload/save behavior, recovery cleanup and all mutation policy. A missing/closed choice defaults to Keep editing so the unresolved conflict remains protected.

## Per-document view modes share semantics and pane geometry

The shared `WorkbenchDocumentViewMode` defines Split, EditorOnly and PreviewOnly, and `WorkbenchPaneGeometry.ApplyDocumentView` maps those values to pane visibility and split geometry. Host controls remain capability-specific: Full has Split/PreviewOnly, and Markdown has all three. Hosts own tab state and document policy. Full skips document-state capture during destination-tab mode activation so the old editor viewport cannot replace the destination's saved scroll position.


## ENH-357 work-streams in Axiom Markdown

The window owns live documents separately from the visible tab collection. A workspace arrangement projects ordered references over those documents. Named references are relative to the normalized workspace root, and untitled references use the existing recovery key. The versioned arrangement lives in an additive table in the existing editor-state database. Markdown sources do not carry arrangement metadata.

A stream switch prepares its destination, protects dirty live documents, saves the arrangement in a SQLite statement, and then changes the visible tabs. Draft protection is committed before the arrangement, so a failed arrangement save can leave a valid recovery draft and the previous view. Existing protection, external-change checks and explicit shutdown choices apply to hidden drafts. General holds drafts that would otherwise lose their final reference. External tabs follow window scope. The selector derives its unsaved marker from live draft state. Full adoption is tracked by ENH-358.

## Windows path links (ENH-370)

Both editions route explicit `file:///` drive-letter links through the same Windows launch policy, after the preview resolves the link to the current Markdown source. The confirmation shows the decoded path before any filesystem lookup. Explorer handles directories and Windows Shell handles existing files. Relative Markdown links, navigation history and exports use their existing paths.
